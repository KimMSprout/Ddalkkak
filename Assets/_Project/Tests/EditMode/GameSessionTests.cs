using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using Game.Infrastructure;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class GameSessionTests
    {
        private LocalMockBackend _backend;
        private GameSession _session;

        [SetUp]
        public void SetUp()
        {
            var data = new MasterData(TestData.LoadTables());
            _backend = new LocalMockBackend(data);
            _session = new GameSession(new ResourcesMasterDataSource(), _backend, _backend);
        }

        [Test]
        public void SignIn_ChecksPasswordAndRestoresProgress()
        {
            Assert.That(Wait(_session.SignUpAsync("player", "pass1", default)), Is.EqualTo(AuthStatus.Success));
            Finish(100);
            Assert.That(Wait(_session.SignUpAsync("player", "pass2", default)), Is.EqualTo(AuthStatus.IdTaken));
            Assert.That(Wait(_session.SignInAsync("player", "pass2", default)), Is.EqualTo(AuthStatus.WrongCredentials));

            Assert.That(Wait(_session.SignUpAsync("other", "pass", default)), Is.EqualTo(AuthStatus.Success));
            Assert.That(_session.Progress.Storage, Is.EqualTo(0));

            Assert.That(Wait(_session.SignInAsync("player", "pass1", default)), Is.EqualTo(AuthStatus.Success));
            Assert.That(_session.Progress.Storage, Is.EqualTo(100));
        }

        [Test]
        public void FinishRun_SameRunTwice_PaysOnce()
        {
            Wait(_session.SignUpAsync("player", "pass", default));
            _session.StartRun();
            var result = new RunResult("desktop", 70, 10, 1, 60);

            Assert.That(Wait(_session.FinishRunAsync(result, default)), Is.True);
            Assert.That(Wait(_session.FinishRunAsync(result, default)), Is.True);

            Assert.That(_session.Progress.Storage, Is.EqualTo(70));
            Assert.That(_session.Profile.BestReward, Is.EqualTo(70));
        }

        [Test]
        public void Purchases_ChangeStateOnlyWhenAccepted()
        {
            Wait(_session.SignUpAsync("player", "pass", default));
            Finish(1000);

            Assert.That(_session.TrySelectFolder("download"), Is.False);
            Assert.That(Wait(_session.InstallProgramAsync("download_manager", default)), Is.False);
            Assert.That(Wait(_session.InstallProgramAsync("unzipper", default)), Is.True);
            Assert.That(Wait(_session.InstallProgramAsync("download_manager", default)), Is.True);
            Assert.That(_session.TrySelectFolder("download"), Is.True);
            Assert.That(Wait(_session.BuySkillAsync("click_damage_1", default)), Is.True);
            Assert.That(_session.Progress.Storage, Is.EqualTo(40));
            Assert.That(_session.StartRun().Stats[StatId.ClickDamage], Is.EqualTo(4));
        }

        private void Finish(long reward)
        {
            _session.StartRun();
            Wait(_session.FinishRunAsync(new RunResult("desktop", reward, 1, 0, 60), default));
        }

        private static T Wait<T>(UniTask<T> task) => task.GetAwaiter().GetResult();
    }
}
