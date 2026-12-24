using System.Collections.Generic;
using System.Linq;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests
{
    /// <summary>폭주 갈래: 블루 스크린, 카드 폭포, 휴지통 블랙홀, 지뢰 찾기, 디스크 조각 모음.</summary>
    public sealed class CrashSkillTests
    {
        private static readonly StatId[] Skills =
        {
            StatId.BlueScreenDamage, StatId.CardChance, StatId.BinDamage, StatId.MineChance, StatId.DefragDamage
        };

        [Test]
        public void WithoutSkills_NothingHappens()
        {
            var run = Start(FileKind.Normal);
            Assert.That(Collect(run, 20).Any(e => e.Type != RunEventType.FileSpawned), Is.False);
            Assert.That(run.HasBlueScreen, Is.False);
        }

        [Test]
        public void BlueScreen_ShowsFirstThenDestroysEverythingOnNextTick()
        {
            var tables = Tables(FileKind.Normal);
            tables.config.blueScreenFiles = 1;
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.BlueScreenDamage, StatOp.Add, 100);
            TestData.ClickUntilDestroyed(run, run.Files[0]);
            var elapsed = run.ElapsedSeconds;
            var files = run.Files.ToArray();

            run.Step(new RunInput(0, 0, false));
            Assert.That(run.Events.Single().Type, Is.EqualTo(RunEventType.BlueScreen));
            Assert.That(run.Events.Single().Value, Is.EqualTo(files.Length));
            Assert.That(run.ElapsedSeconds, Is.EqualTo(elapsed), "화면을 띄우는 동안 시간은 흐르지 않는다");
            Assert.That(files.All(file => file.IsAlive), Is.True);

            run.Step(new RunInput(0, 0, false));
            Assert.That(files.Any(file => file.IsAlive), Is.False);
        }

        [Test]
        public void BlueScreen_WaitsUntilEnoughFiles()
        {
            var tables = Tables(FileKind.Normal);
            tables.config.blueScreenFiles = 1;
            tables.config.blueScreenMinTargets = tables.config.maxFiles + 1;
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.BlueScreenDamage, StatOp.Add, 100);
            TestData.ClickUntilDestroyed(run, run.Files[0]);

            Assert.That(Collect(run, 5).Any(e => e.Type == RunEventType.BlueScreen), Is.False);
            Assert.That(run.BlueScreenCharge, Is.EqualTo(run.BlueScreenRequired), "게이지는 찬 채로 기다린다");
        }

        [Test]
        public void Cards_LaunchOnCriticalAndHitEachFileOnce()
        {
            var tables = Tables(FileKind.Normal);
            tables.config.critChance = 1;
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.CardChance, StatOp.Add, 1);
            var clicked = run.Files[0];
            run.Step(new RunInput(clicked.X, clicked.Y, true));
            Assert.That(run.Cards.Count, Is.EqualTo(tables.config.cardCount));

            var hits = Collect(run, 10).Where(e => e.Type == RunEventType.FileDamaged).ToArray();
            Assert.That(hits, Is.Not.Empty);
            Assert.That(hits.GroupBy(e => e.File.Id).Max(group => group.Count()), Is.LessThanOrEqualTo(tables.config.cardCount));
            Assert.That(run.Cards, Is.Empty, "화면 밖으로 나가면 사라진다");
        }

        [Test]
        public void Bin_SwallowsNearbyFilesButNotPopups()
        {
            var tables = Tables(FileKind.Normal, FileKind.Popup);
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.BinDamage, StatOp.Add, 100);
            var events = Collect(run, tables.config.binInterval + 0.1);

            var opened = events.Single(e => e.Type == RunEventType.BinOpened);
            var swallowed = events.Where(e => e.Type == RunEventType.BinSwallowed).Select(e => e.File).ToArray();
            Assert.That(swallowed.Length, Is.EqualTo((int)opened.Value).And.InRange(1, tables.config.binTargets));
            Assert.That(swallowed.All(file => file.Kind == FileKind.Normal && !file.IsAlive), Is.True);
            Assert.That(swallowed.All(file => file.Overlaps(opened.X, opened.Y, tables.config.binRange)), Is.True);
        }

        [Test]
        public void Mines_ExplodeAfterFuseAndChain()
        {
            var tables = Tables(FileKind.Normal);
            tables.config.mineDamageRatio = 100;
            tables.config.mineRadius = 3;
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.MineChance, StatOp.Add, 1);
            TestData.ClickUntilDestroyed(run, run.Files[0]);
            Assert.That(run.Mines.Count, Is.EqualTo(1));

            Assert.That(Collect(run, tables.config.mineFuseSeconds - 0.1).Any(e => e.Type == RunEventType.MineExploded), Is.False);
            Assert.That(Collect(run, 3).Count(e => e.Type == RunEventType.MineExploded), Is.GreaterThan(1), "부서진 파일이 다시 지뢰를 남긴다");
        }

        [Test]
        public void Defrag_SweepsRowOnceFromLeftToRight()
        {
            var tables = Tables(FileKind.Normal);
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.DefragDamage, StatOp.Add, 0.1);
            var hits = Collect(run, tables.config.defragInterval + tables.config.defragSeconds + 0.1)
                .Where(e => e.Type == RunEventType.FileDamaged).Select(e => e.File).ToArray();

            Assert.That(hits, Is.Not.Empty.And.Unique);
            Assert.That(hits.Select(file => file.X), Is.Ordered);
            Assert.That(hits.Max(file => file.Y) - hits.Min(file => file.Y), Is.LessThanOrEqualTo(tables.config.defragHeight));
            Assert.That(run.IsDefragmenting, Is.False);
        }

        [Test]
        public void EncryptedFiles_IgnoreAllSkills()
        {
            var tables = Tables(FileKind.Encrypted);
            tables.config.critChance = 1;
            tables.config.blueScreenFiles = 1;
            var run = TestData.StartRun(tables);
            foreach (var skill in Skills) run.Stats.Apply(skill, StatOp.Add, 100);
            TestData.ClickUntilDestroyed(run, run.Files[0]);

            Assert.That(Collect(run, 30).Any(e => e.Type == RunEventType.FileDamaged), Is.False);
        }

        [Test]
        public void AllSkills_SameSeedGivesSameResult()
        {
            Assert.That(PlayAll(7), Is.EqualTo(PlayAll(7)));
        }

        private static string PlayAll(ulong seed)
        {
            var run = TestData.StartRun(TestData.LoadTables(), seed);
            foreach (var skill in Skills) run.Stats.Apply(skill, StatOp.Add, 0.5);
            for (var tick = 0; run.Phase != RunPhase.Finished; tick++)
            {
                if (run.Phase == RunPhase.ChoosingAugment) run.ChooseAugment(0);
                else run.Step(new RunInput(tick % 160 / 10.0, tick % 80 / 10.0, tick % 10 == 0));
            }

            return $"{run.Reward} {run.DestroyedFiles} {run.Level} {run.ElapsedSeconds}";
        }

        private static RunSimulation Start(FileKind kind) => TestData.StartRun(Tables(kind));

        private static MasterDataTables Tables(params FileKind[] kinds)
        {
            var tables = TestData.OnlyFiles(kinds);
            tables.config.levelBaseFiles = 9999;
            tables.config.autoRadius = 0;
            return tables;
        }

        private static List<RunEvent> Collect(RunSimulation run, double seconds)
        {
            var events = new List<RunEvent>();
            for (var tick = 0; tick < seconds / RunSimulation.TickSeconds; tick++)
            {
                run.Step(new RunInput(0, 0, false));
                events.AddRange(run.Events);
            }

            return events;
        }
    }
}
