using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;

namespace Game.Infrastructure
{
    /// <summary>빌드에 들어 있는 기본 기획 데이터를 쓴다.</summary>
    public sealed class ResourcesMasterDataSource : IMasterDataSource
    {
        public UniTask<MasterData> LoadAsync(CancellationToken ct) =>
            UniTask.FromResult(new MasterData(MasterDataJson.LoadDefaultTables()));
    }
}
