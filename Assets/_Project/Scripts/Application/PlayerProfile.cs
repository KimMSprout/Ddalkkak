using Game.Domain;

namespace Game.Application
{
    /// <summary>서버에 저장되는 유저 한 명의 상태.</summary>
    public sealed class PlayerProfile
    {
        public PlayerProfile(PlayerProgress progress, long bestReward)
        {
            Progress = progress;
            BestReward = bestReward;
        }

        public PlayerProgress Progress { get; }
        public long BestReward { get; }
    }
}
