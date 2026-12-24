using System.Linq;
using Game.BalanceSim;
using Game.Domain;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class RunSimulationTests
    {
        [Test]
        public void SameSeedAndInputs_GiveSameResult()
        {
            var data = new MasterData(TestData.LoadTables());

            string Play(ulong seed)
            {
                var r = CampaignSimulator.PlayRun(data, new PlayerProgress(), BotKind.Click, "desktop", seed);
                return $"{r.Reward} {r.DestroyedFiles} {r.Level} {r.Seconds:R}";
            }

            Assert.That(Play(7), Is.EqualTo(Play(7)));
            Assert.That(Play(7), Is.Not.EqualTo(Play(8)));
        }

        [Test]
        public void Run_WithoutKills_EndsAfterRunSeconds()
        {
            var run = TestData.StartRun(TestData.OnlyFiles(FileKind.Normal));

            TestData.Advance(run, 1000);

            Assert.That(run.Phase, Is.EqualTo(RunPhase.Finished));
            Assert.That(run.CreateResult().Seconds, Is.EqualTo(60).Within(0.05));
            Assert.That(run.Files.Count, Is.EqualTo(20), "파일 수 상한");
        }

        [Test]
        public void AutoDamage_HitsFilesInRadiusOnly_AndSkipsEncrypted()
        {
            var normal = TestData.OnlyFiles(FileKind.Normal);
            normal.config.autoDamage = 2;
            var run = TestData.StartRun(normal);
            var center = run.Files[0];
            var near = run.Files.Where(f => f.Overlaps(center.X, center.Y, 1)).ToArray();
            var far = run.Files.Except(near).ToArray();

            TestData.Advance(run, 0.55, center.X, center.Y);

            Assert.That(near.Select(f => f.Hp), Is.All.EqualTo(8));
            Assert.That(far.Select(f => f.Hp), Is.All.EqualTo(10));

            var encrypted = TestData.OnlyFiles(FileKind.Encrypted);
            encrypted.config.autoDamage = 2;
            encrypted.config.autoRadius = 0; // 커서가 닿은 파일만
            var encryptedRun = TestData.StartRun(encrypted);
            var target = encryptedRun.Files[0];

            TestData.Advance(encryptedRun, 3, target.X, target.Y);
            Assert.That(target.Hp, Is.EqualTo(target.MaxHp));

            TestData.ClickUntilDestroyed(encryptedRun, target);
            Assert.That(target.IsAlive, Is.False);
            Assert.That(encryptedRun.Reward, Is.EqualTo(4));
        }

        [Test]
        public void Click_HitsSameFilesAsAutoDamage()
        {
            int[] DamagedFiles(double autoDamage, bool click)
            {
                var tables = TestData.OnlyFiles(FileKind.Normal);
                tables.config.autoDamage = autoDamage;
                tables.config.autoRadius = 2;
                var run = TestData.StartRun(tables);
                var center = run.Files[0];
                if (click) run.Step(new RunInput(center.X, center.Y, true));
                else TestData.Advance(run, 0.55, center.X, center.Y);
                return run.Files.Where(f => f.Hp < f.MaxHp).Select(f => f.Id).ToArray();
            }

            var clicked = DamagedFiles(0, true);

            Assert.That(clicked.Length, Is.GreaterThan(1));
            Assert.That(clicked, Is.EqualTo(DamagedFiles(2, false)));
        }

        [Test]
        public void Popup_BlocksClicksOnFilesBehindIt()
        {
            for (ulong seed = 1; seed < 100; seed++)
            {
                var run = TestData.StartRun(TestData.OnlyFiles(FileKind.Normal, FileKind.Popup), seed);
                var popup = run.Files.FirstOrDefault(f => f.Kind == FileKind.Popup);
                var covered = run.Files.FirstOrDefault(f => f.Kind == FileKind.Normal && popup != null && popup.Contains(f.X, f.Y));
                if (covered == null) continue;

                run.Step(new RunInput(covered.X, covered.Y, true));

                Assert.That(covered.Hp, Is.EqualTo(covered.MaxHp));
                Assert.That(run.Files.Any(f => f.Kind == FileKind.Popup && f.Hp < f.MaxHp), Is.True);
                Assert.That(run.Files.Count(f => f.Kind == FileKind.Popup), Is.LessThanOrEqualTo(2));
                return;
            }

            Assert.Fail("팝업에 가려진 파일이 있는 시드를 찾지 못했습니다.");
        }

        [Test]
        public void Zip_BurstsIntoNormalFiles_WithoutOverlap()
        {
            var tables = TestData.OnlyFiles(FileKind.Zip);
            tables.config.autoRadius = 0; // 커서가 닿은 파일만
            var run = TestData.StartRun(tables);

            TestData.ClickUntilDestroyed(run, run.Files[0]);

            Assert.That(run.Files.Count(f => f.Kind == FileKind.Normal), Is.EqualTo(4));
            Assert.That(run.Files.Select(f => (f.X, f.Y)).Distinct().Count(), Is.EqualTo(run.Files.Count));
            Assert.That(run.Reward, Is.EqualTo(0));
        }

        [Test]
        public void Virus_InfectsNearbyFileOnce()
        {
            var run = TestData.StartRun(TestData.OnlyFiles(FileKind.Normal, FileKind.Virus));

            TestData.Advance(run, 4.9);
            Assert.That(run.Files.Any(f => f.IsInfected), Is.False);

            TestData.Advance(run, 30);
            var infected = run.Files.Where(f => f.IsInfected).ToArray();
            Assert.That(infected, Is.Not.Empty);
            Assert.That(infected.Select(f => f.Kind), Has.None.EqualTo(FileKind.Virus));
            Assert.That(infected.Select(f => f.MaxHp), Is.All.EqualTo(15));
        }

        [Test]
        public void Clock_ExtendsTime_UpToLimit()
        {
            var tables = TestData.OnlyFiles(FileKind.Clock);
            tables.config.autoDamage = 1000;
            tables.config.autoRadius = 100;
            var run = TestData.StartRun(tables);

            TestData.Advance(run, 0.55);
            Assert.That(run.ExtraSeconds, Is.EqualTo(30));

            TestData.Advance(run, 1000);
            Assert.That(run.CreateResult().Seconds, Is.EqualTo(90).Within(0.05));
        }

        [Test]
        public void LevelUp_PausesUntilAugmentIsChosen()
        {
            var tables = TestData.OnlyFiles(FileKind.Normal);
            tables.config.autoDamage = 1000;
            tables.config.autoRadius = 100;
            var run = TestData.StartRun(tables);

            while (run.Phase == RunPhase.Playing) run.Step(new RunInput(8, 4, false));
            Assert.That(run.Phase, Is.EqualTo(RunPhase.ChoosingAugment));
            Assert.That(run.AugmentChoices.Select(a => a.id).Distinct().Count(), Is.EqualTo(3));

            var remaining = run.RemainingSeconds;
            run.Step(new RunInput(8, 4, false));
            Assert.That(run.RemainingSeconds, Is.EqualTo(remaining));

            var chosen = run.AugmentChoices[1].id;
            run.ChooseAugment(1);
            Assert.That(run.Phase, Is.EqualTo(RunPhase.Playing));
            Assert.That(run.AugmentStacks[chosen], Is.EqualTo(1));
        }

        [Test]
        public void LockedFiles_DoNotSpawn()
        {
            var run = TestData.StartRun(TestData.LoadTables());
            for (var i = 0; i < 10; i++)
            {
                Assert.That(run.Files.Select(f => f.Kind), Has.None.EqualTo(FileKind.Zip).And.None.EqualTo(FileKind.Virus));
                TestData.Advance(run, 5, 8, 4);
            }
        }

        [Test]
        public void Quit_KeepsRewardEarnedSoFar()
        {
            var run = TestData.StartRun(TestData.OnlyFiles(FileKind.Normal));
            TestData.ClickUntilDestroyed(run, run.Files[0]);
            var reward = run.Reward;
            Assert.That(reward, Is.GreaterThan(0));

            run.Quit();

            var result = run.CreateResult();
            Assert.That(result.Reward, Is.EqualTo(reward));
            Assert.That(result.Seconds, Is.LessThan(60));
            Assert.Throws<System.InvalidOperationException>(() => run.Quit());
        }

        [Test]
        public void Dog_WalksToFilesAndBites()
        {
            var tables = TestData.OnlyFiles(FileKind.Normal);
            var run = TestData.StartRun(tables);
            TestData.Advance(run, 5);
            Assert.That(run.HasDog, Is.False);
            Assert.That(run.Files.All(file => file.Hp == file.MaxHp), Is.True, "찍기 전에는 물지 않는다");

            run.Stats.Apply(StatId.DogBiteRate, StatOp.Add, 1);
            var bites = 0;
            for (var tick = 0; tick < 600; tick++)
            {
                if (run.Phase == RunPhase.ChoosingAugment) run.ChooseAugment(0);
                run.Step(new RunInput(0, 0, false));
                foreach (var bite in run.Events.Where(e => e.Type == RunEventType.DogBit))
                {
                    bites++;
                    Assert.That(bite.File.Overlaps(run.DogX, run.DogY, tables.config.dogBiteRange + 0.01), Is.True, "옆에 있는 파일만 문다");
                }
            }

            Assert.That(bites, Is.InRange(5, 10));
        }

        [Test]
        public void Dog_NeverGetsStuckNextToFile()
        {
            var tables = TestData.OnlyFiles(FileKind.Normal);
            tables.config.levelBaseFiles = 9999;
            for (ulong seed = 1; seed <= 100; seed++)
            {
                var run = TestData.StartRun(tables, seed);
                run.Stats.Apply(StatId.DogBiteRate, StatOp.Add, 1);
                run.Stats.Apply(StatId.ClickDamage, StatOp.Add, 100);
                TestData.Advance(run, 10);
                Assert.That(run.DestroyedFiles, Is.GreaterThanOrEqualTo(5), $"시드 {seed}");
            }
        }

        [TestCase(FileKind.Encrypted)]
        [TestCase(FileKind.Popup)]
        public void Dog_IgnoresFile(FileKind kind)
        {
            var run = TestData.StartRun(TestData.OnlyFiles(kind));
            run.Stats.Apply(StatId.DogBiteRate, StatOp.Add, 1);
            TestData.Advance(run, 5);
            Assert.That(run.Files.Where(file => file.Kind == kind).All(file => file.Hp == file.MaxHp), Is.True);
        }

        [Test]
        public void Static_ArcsToNearbyFilesNotHitByClick()
        {
            var tables = TestData.OnlyFiles(FileKind.Normal);
            tables.config.autoRadius = 0;
            tables.config.staticRange = 100;
            var run = TestData.StartRun(tables);
            run.Stats.Apply(StatId.StaticChance, StatOp.Add, 1);
            var clicked = run.Files[0];

            run.Step(new RunInput(clicked.X, clicked.Y, true));

            var arced = run.Events.Where(e => e.Type == RunEventType.StaticArced).Select(e => e.File).ToArray();
            Assert.That(arced.Length, Is.EqualTo(tables.config.staticTargets));
            Assert.That(arced, Is.Unique);
            Assert.That(arced, Has.No.Member(clicked));
            Assert.That(arced.All(file => file.Hp < file.MaxHp), Is.True);
        }

        [Test]
        public void GoldenFile_MultipliesReward()
        {
            var data = new MasterData(TestData.OnlyFiles(FileKind.Normal));
            var stats = StatSheet.CreateBase(data.Config);
            stats.Apply(StatId.GoldenFileChance, StatOp.Add, 1);
            var run = new RunSimulation(data, new RunSetup("desktop", stats, new string[0], 1));

            Assert.That(run.Files.All(file => file.IsGolden && file.Reward == data.Config.baseFileReward * data.Config.goldenRewardRatio), Is.True);
            Assert.That(TestData.StartRun(TestData.OnlyFiles(FileKind.Normal)).Files.Any(file => file.IsGolden), Is.False);
        }
    }
}
