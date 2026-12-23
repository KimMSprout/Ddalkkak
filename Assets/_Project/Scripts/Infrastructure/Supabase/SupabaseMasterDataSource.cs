using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>
    /// 버전이 바뀌었을 때만 기획 데이터를 내려받아 저장해 둔다.
    /// 통신에 실패하면 저장해 둔 것을, 그것도 없으면 빌드에 들어 있는 기본값을 쓴다.
    /// </summary>
    public sealed class SupabaseMasterDataSource : IMasterDataSource
    {
        [Serializable]
        private sealed class VersionRow
        {
            public long version;
        }

        [Serializable]
        private sealed class MasterDataRow
        {
            public long version;
            public MasterDataTables data;
        }

        private readonly SupabaseClient _client;
        private readonly string _cacheKey;

        public SupabaseMasterDataSource(SupabaseClient client, string cacheKey = "master_data")
        {
            _client = client;
            _cacheKey = cacheKey;
        }

        public async UniTask<MasterData> LoadAsync(CancellationToken ct)
        {
            var cached = PlayerPrefs.GetString(_cacheKey, "");
            var version = await _client.SendAsync("/rest/v1/data_version?select=version", null, ct);
            if (version.IsSuccess && ReadVersion(cached) != version.Read<VersionRow>().version)
            {
                var latest = await _client.SendAsync("/rest/v1/master_data?select=version,data", null, ct);
                if (latest.IsSuccess && TryParse(latest.Body, out var downloaded))
                {
                    PlayerPrefs.SetString(_cacheKey, latest.Body);
                    PlayerPrefs.Save();
                    return downloaded;
                }
            }

            return TryParse(cached, out var data) ? data : new MasterData(MasterDataJson.LoadDefaultTables());
        }

        private static long ReadVersion(string json) => json == "" ? 0 : JsonUtility.FromJson<VersionRow>(json).version;

        private static bool TryParse(string json, out MasterData data)
        {
            data = null;
            if (json == "") return false;

            try
            {
                data = new MasterData(JsonUtility.FromJson<MasterDataRow>(json).data);
                return true;
            }
            catch (Exception exception) when (exception is ArgumentException || exception is NullReferenceException)
            {
                Debug.LogError("서버의 기획 데이터를 쓸 수 없어 이전 데이터를 씁니다. " + exception.Message);
                return false;
            }
        }
    }
}
