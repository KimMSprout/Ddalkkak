using System.Threading;
using Game.Application;
using Game.Infrastructure;
using NUnit.Framework;

namespace Game.Tests
{
    public sealed class LocalMockBackendTests
    {
        [Test]
        public void SignIn_AfterSignUp_ChecksPassword()
        {
            var backend = new LocalMockBackend();

            Assert.That(SignUp(backend, "pass1"), Is.EqualTo(AuthStatus.Success));
            Assert.That(SignUp(backend, "pass2"), Is.EqualTo(AuthStatus.IdTaken));
            Assert.That(SignIn(backend, "pass1"), Is.EqualTo(AuthStatus.Success));
            Assert.That(SignIn(backend, "pass2"), Is.EqualTo(AuthStatus.WrongCredentials));
        }

        private static AuthStatus SignUp(IAuthBackend backend, string password) =>
            backend.SignUpAsync("player", password, CancellationToken.None).GetAwaiter().GetResult();

        private static AuthStatus SignIn(IAuthBackend backend, string password) =>
            backend.SignInAsync("player", password, CancellationToken.None).GetAwaiter().GetResult();
    }
}
