using System.Linq;
using Game.BalanceSim;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>기획 6장의 통과 기준. 기획 데이터를 고치면 여기서 걸린다.</summary>
    public sealed class BalanceTests
    {
        private const int CampaignCount = 24;

        [Test]
        public void ClickBot_ReachesEndingIn18To24Runs()
        {
            var results = CampaignSimulator.RunMany(new MasterData(TestData.LoadTables()), BotKind.Click, CampaignCount);

            Assert.That(results.All(r => r.ReachedEnding), Is.True);
            Assert.That(BalanceReport.Median(results.Select(r => r.Runs.Count)), Is.InRange(18, 24));
        }

        [Test]
        public void IdleBot_ReachesEnding()
        {
            var results = CampaignSimulator.RunMany(new MasterData(TestData.LoadTables()), BotKind.Idle, CampaignCount);

            Assert.That(results.All(r => r.ReachedEnding), Is.True);
        }
    }
}
