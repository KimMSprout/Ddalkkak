using System;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class PlayerProgressTests
    {
        private MasterData _data;

        [SetUp]
        public void SetUp() => _data = new MasterData(TestData.LoadTables());

        [Test]
        public void BuySkill_NeedsNeighborAndSpendsStorage()
        {
            var progress = new PlayerProgress();
            progress.AddStorage(24);

            Assert.That(progress.TryBuySkill(_data, "crit_chance_1"), Is.False, "이어진 노드를 먼저 찍어야 한다");
            Assert.That(progress.TryBuySkill(_data, "click_damage_1"), Is.True);
            Assert.That(progress.TryBuySkill(_data, "click_damage_1"), Is.False, "같은 노드는 한 번만");
            Assert.That(progress.TryBuySkill(_data, "crit_chance_1"), Is.False, "15 MB가 필요한데 14 MB뿐");
            Assert.That(progress.Storage, Is.EqualTo(14));
            Assert.That(progress.CreateStats(_data)[StatId.ClickDamage], Is.EqualTo(4));
        }

        [Test]
        public void InstallProgram_FollowsOrderAndUnlocksFolder()
        {
            var cost = _data.Program("unzipper").cost + _data.Program("download_manager").cost;
            var progress = new PlayerProgress(cost + 50, Array.Empty<string>(), Array.Empty<string>());
            var download = _data.Folder("download");

            Assert.That(progress.TryInstallProgram(_data, "download_manager"), Is.False);
            Assert.That(progress.TryInstallProgram(_data, "unzipper"), Is.True);
            Assert.That(progress.IsUnlocked(download.requiredProgram), Is.False);
            Assert.That(progress.TryInstallProgram(_data, "download_manager"), Is.True);
            Assert.That(progress.IsUnlocked(download.requiredProgram), Is.True);
            Assert.That(progress.Storage, Is.EqualTo(50));
        }

        [Test]
        public void MasterData_RejectsUnknownStat()
        {
            var tables = TestData.LoadTables();
            tables.augments[0].stat = "Typo";

            Assert.Throws<ArgumentException>(() => new MasterData(tables));
        }
    }
}
