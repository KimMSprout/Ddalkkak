using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;

namespace Game.Infrastructure
{
    /// <summary>서버 없이 플레이하기 위한 가짜 구현. 메모리에만 저장하므로 종료하면 사라진다.</summary>
    public sealed class LocalMockBackend : IAuthBackend
    {
        private readonly Dictionary<string, string> _passwords = new Dictionary<string, string>();

        public UniTask<AuthStatus> SignUpAsync(string id, string password, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            return UniTask.FromResult(_passwords.TryAdd(id, password) ? AuthStatus.Success : AuthStatus.IdTaken);
        }

        public UniTask<AuthStatus> SignInAsync(string id, string password, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            var matches = _passwords.TryGetValue(id, out var saved) && saved == password;
            return UniTask.FromResult(matches ? AuthStatus.Success : AuthStatus.WrongCredentials);
        }
    }
}
