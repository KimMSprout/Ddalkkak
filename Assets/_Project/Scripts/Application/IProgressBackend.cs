using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Domain;

namespace Game.Application
{
    /// <summary>
    /// 성장 상태의 저장소. 비용과 조건은 서버가 확인하며, 성공하면 바뀐 뒤의 프로필을,
    /// 거절되거나 통신에 실패하면 null을 돌려준다. 먼저 로그인해야 한다.
    /// </summary>
    public interface IProgressBackend
    {
        /// <summary>통신이 끊겨 아직 저장하지 못한 판이 있는지. 다음 통신 때 자동으로 다시 보낸다.</summary>
        bool HasUnsavedRuns { get; }

        UniTask<PlayerProfile> LoadAsync(CancellationToken ct);

        /// <summary>같은 runId를 두 번 보내도 한 번만 정산된다.</summary>
        UniTask<PlayerProfile> FinishRunAsync(Guid runId, RunResult result, CancellationToken ct);

        UniTask<PlayerProfile> BuySkillAsync(string skillId, CancellationToken ct);
        UniTask<PlayerProfile> InstallProgramAsync(string programId, CancellationToken ct);
    }
}
