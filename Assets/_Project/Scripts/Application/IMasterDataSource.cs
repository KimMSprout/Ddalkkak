using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Domain;

namespace Game.Application
{
    public interface IMasterDataSource
    {
        UniTask<MasterData> LoadAsync(CancellationToken ct);
    }
}
