using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Domain;

namespace Game.Application
{
    /// <summary>로그인부터 판, 정산, 구매까지의 유즈케이스와 현재 유저 상태.</summary>
    public sealed class GameSession
    {
        private readonly IMasterDataSource _masterData;
        private readonly IAuthBackend _auth;
        private readonly IProgressBackend _backend;
        private Guid _runId;

        public GameSession(IMasterDataSource masterData, IAuthBackend auth, IProgressBackend backend)
        {
            _masterData = masterData;
            _auth = auth;
            _backend = backend;
        }

        /// <summary>로그인한 유저만 읽을 수 있어서 로그인할 때 받는다.</summary>
        public MasterData Data { get; private set; }
        public PlayerProfile Profile { get; private set; }
        public PlayerProgress Progress => Profile.Progress;
        /// <summary>바로 시작할 폴더. 마지막으로 고른 폴더이고, 새 폴더가 열리면 그 폴더로 바뀐다.</summary>
        public string SelectedFolderId { get; private set; }
        /// <summary>이번 접속에서 판을 하나라도 끝냈는지.</summary>
        public bool HasFinishedRun { get; private set; }
        /// <summary>통신이 끊겨 저장을 기다리는 판이 있는지.</summary>
        public bool HasUnsavedRuns => _backend.HasUnsavedRuns;
        public bool HasReachedEnding => Progress.NextProgram(Data) == null;

        public UniTask<AuthStatus> SignUpAsync(string id, string password, CancellationToken ct) =>
            EnterAsync(_auth.SignUpAsync(id, password, ct), ct);

        public UniTask<AuthStatus> SignInAsync(string id, string password, CancellationToken ct) =>
            EnterAsync(_auth.SignInAsync(id, password, ct), ct);

        public bool TrySelectFolder(string folderId)
        {
            if (!Progress.IsUnlocked(Data.Folder(folderId).requiredProgram)) return false;
            SelectedFolderId = folderId;
            return true;
        }

        public RunSimulation StartRun()
        {
            _runId = Guid.NewGuid();
            var seed = BitConverter.ToUInt64(_runId.ToByteArray(), 0);
            return new RunSimulation(Data, new RunSetup(SelectedFolderId, Progress.CreateStats(Data), Progress.Programs, seed));
        }

        /// <returns>저장에 성공했는지. 실패했을 때 HasUnsavedRuns면 나중에 다시 보내고, 아니면 서버가 거절한 것이다.</returns>
        public async UniTask<bool> FinishRunAsync(RunResult result, CancellationToken ct)
        {
            HasFinishedRun = true;
            return Accept(await _backend.FinishRunAsync(_runId, result, ct));
        }

        /// <summary>서버의 상태를 다시 읽는다. 저장하지 못한 판이 있으면 함께 보낸다.</summary>
        public async UniTask<bool> RefreshAsync(CancellationToken ct) => Accept(await _backend.LoadAsync(ct));

        public async UniTask<bool> BuySkillAsync(string skillId, CancellationToken ct) =>
            Accept(await _backend.BuySkillAsync(skillId, ct));

        public async UniTask<bool> InstallProgramAsync(string programId, CancellationToken ct)
        {
            if (!Accept(await _backend.InstallProgramAsync(programId, ct))) return false;

            foreach (var folder in Data.Folders)
            {
                if (folder.requiredProgram == programId) SelectedFolderId = folder.id;
            }

            return true;
        }

        private async UniTask<AuthStatus> EnterAsync(UniTask<AuthStatus> authentication, CancellationToken ct)
        {
            var status = await authentication;
            if (status != AuthStatus.Success) return status;

            Data = await _masterData.LoadAsync(ct);
            SelectedFolderId = Data.Folders[0].id;
            HasFinishedRun = false;
            if (!await RefreshAsync(ct)) return AuthStatus.NetworkError;

            // 폴더는 쉬운 순서대로 있으므로 열린 것 중 마지막이 가장 어려운 폴더다
            foreach (var folder in Data.Folders) TrySelectFolder(folder.id);
            return AuthStatus.Success;
        }

        private bool Accept(PlayerProfile profile)
        {
            if (profile == null) return false;
            Profile = profile;
            return true;
        }
    }
}
