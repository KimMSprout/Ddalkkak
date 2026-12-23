using System.Threading;
using Cysharp.Threading.Tasks;

namespace Game.Application
{
    public enum AuthStatus
    {
        Success,
        IdTaken,
        WrongCredentials,
        NetworkError
    }

    public interface IAuthBackend
    {
        UniTask<AuthStatus> SignUpAsync(string id, string password, CancellationToken ct);
        UniTask<AuthStatus> SignInAsync(string id, string password, CancellationToken ct);
    }
}
