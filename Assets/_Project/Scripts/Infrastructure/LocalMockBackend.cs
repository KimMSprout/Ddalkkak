using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;

namespace Game.Infrastructure
{
    /// <summary>서버 없이 플레이하기 위한 가짜 구현. 메모리에만 저장하므로 종료하면 사라진다.</summary>
    public sealed class LocalMockBackend : IAuthBackend, IProgressBackend
    {
        private sealed class Account
        {
            public string Password;
            public PlayerProgress Progress = new PlayerProgress();
            public long BestReward;
            public readonly HashSet<Guid> FinishedRuns = new HashSet<Guid>();
        }

        private readonly MasterData _data;
        private readonly Dictionary<string, Account> _accounts = new Dictionary<string, Account>();
        private Account _current;

        public LocalMockBackend(MasterData data)
        {
            _data = data;
        }

        public bool HasUnsavedRuns => false;

        public UniTask<AuthStatus> SignUpAsync(string id, string password, CancellationToken ct)
        {
            if (_accounts.ContainsKey(id)) return UniTask.FromResult(AuthStatus.IdTaken);

            _current = new Account { Password = password };
            _accounts.Add(id, _current);
            return UniTask.FromResult(AuthStatus.Success);
        }

        public UniTask<AuthStatus> SignInAsync(string id, string password, CancellationToken ct)
        {
            if (!_accounts.TryGetValue(id, out var account) || account.Password != password)
                return UniTask.FromResult(AuthStatus.WrongCredentials);

            _current = account;
            return UniTask.FromResult(AuthStatus.Success);
        }

        public UniTask<PlayerProfile> LoadAsync(CancellationToken ct) => UniTask.FromResult(CreateProfile());

        public UniTask<PlayerProfile> FinishRunAsync(Guid runId, RunResult result, CancellationToken ct)
        {
            if (_current.FinishedRuns.Add(runId))
            {
                _current.Progress.AddStorage(result.Reward);
                _current.BestReward = Math.Max(_current.BestReward, result.Reward);
            }

            return UniTask.FromResult(CreateProfile());
        }

        public UniTask<PlayerProfile> BuySkillAsync(string skillId, CancellationToken ct) =>
            UniTask.FromResult(_current.Progress.TryBuySkill(_data, skillId) ? CreateProfile() : null);

        public UniTask<PlayerProfile> InstallProgramAsync(string programId, CancellationToken ct) =>
            UniTask.FromResult(_current.Progress.TryInstallProgram(_data, programId) ? CreateProfile() : null);

        // 클라이언트가 서버 상태를 직접 바꾸지 못하도록 사본을 준다
        private PlayerProfile CreateProfile()
        {
            var progress = _current.Progress;
            return new PlayerProfile(new PlayerProgress(progress.Storage, progress.Skills, progress.Programs), _current.BestReward);
        }
    }
}
