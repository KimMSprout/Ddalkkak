using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>
    /// 구매와 정산은 RPC로만 한다. 규칙은 supabase/migrations의 함수에 있다.
    /// 판 결과는 먼저 대기열에 넣고, 어떤 요청이든 보내기 전에 밀린 판부터 보낸다.
    /// </summary>
    public sealed class SupabaseProgressBackend : IProgressBackend
    {
        private const string ProfileColumns = "?select=storage,skills,programs,bestReward:best_reward";

        [Serializable]
        private sealed class ProfileRow
        {
            public long storage;
            public string[] skills;
            public string[] programs;
            public long bestReward;
        }

        [Serializable]
        private sealed class FinishRunRequest
        {
            public string p_run_id;
            public string p_folder_id;
            public double p_seconds;
            public int p_destroyed_files;
            public long p_reward;
        }

        [Serializable]
        private sealed class BuySkillRequest
        {
            public string p_skill_id;
        }

        [Serializable]
        private sealed class InstallProgramRequest
        {
            public string p_program_id;
        }

        private readonly SupabaseClient _client;
        private readonly PendingRuns _pending;

        public SupabaseProgressBackend(SupabaseClient client, PendingRuns pending)
        {
            _client = client;
            _pending = pending;
        }

        public bool HasUnsavedRuns => _pending.First(_client.AccountId) != null;

        public UniTask<PlayerProfile> LoadAsync(CancellationToken ct) =>
            SendAfterPendingAsync("/rest/v1/player_profile" + ProfileColumns, null, ct);

        public async UniTask<PlayerProfile> FinishRunAsync(Guid runId, RunResult result, CancellationToken ct)
        {
            _pending.Add(_client.AccountId, runId, result);
            return await SendPendingAsync(ct);
        }

        public UniTask<PlayerProfile> BuySkillAsync(string skillId, CancellationToken ct) =>
            SendAfterPendingAsync("/rest/v1/rpc/buy_skill" + ProfileColumns,
                JsonUtility.ToJson(new BuySkillRequest { p_skill_id = skillId }), ct);

        public UniTask<PlayerProfile> InstallProgramAsync(string programId, CancellationToken ct) =>
            SendAfterPendingAsync("/rest/v1/rpc/install_program" + ProfileColumns,
                JsonUtility.ToJson(new InstallProgramRequest { p_program_id = programId }), ct);

        private async UniTask<PlayerProfile> SendAfterPendingAsync(string path, string json, CancellationToken ct)
        {
            await SendPendingAsync(ct);
            return ReadProfile(await _client.SendAsync(path, json, ct));
        }

        /// <returns>마지막 판이 저장된 뒤의 프로필. 마지막 판이 저장되지 않았으면 null.</returns>
        private async UniTask<PlayerProfile> SendPendingAsync(CancellationToken ct)
        {
            PlayerProfile profile = null;
            for (var run = _pending.First(_client.AccountId); run != null; run = _pending.First(_client.AccountId))
            {
                var json = JsonUtility.ToJson(new FinishRunRequest
                {
                    p_run_id = run.runId,
                    p_folder_id = run.folderId,
                    p_seconds = run.seconds,
                    p_destroyed_files = run.destroyedFiles,
                    p_reward = run.reward
                });
                var response = await _client.SendAsync("/rest/v1/rpc/finish_run" + ProfileColumns, json, ct);
                profile = ReadProfile(response);
                if (!response.IsSuccess && !response.IsRejected) return null;
                _pending.Remove(run); // 거절된 판은 다시 보내도 거절된다
            }

            return profile;
        }

        private static PlayerProfile ReadProfile(SupabaseResponse response)
        {
            if (!response.IsSuccess)
            {
                Debug.LogWarning($"서버 요청에 실패했습니다: HTTP {response.Status} {response.Body}");
                return null;
            }

            var row = response.Read<ProfileRow>();
            return new PlayerProfile(new PlayerProgress(row.storage, row.skills, row.programs), row.bestReward);
        }
    }
}
