using Game.Domain;
using UnityEngine;

namespace Game.Infrastructure
{
    public static class MasterDataJson
    {
        /// <summary>빌드에 들어 있는 기본 기획 데이터의 Resources 경로.</summary>
        public const string DefaultResourcePath = "MasterData/default";

        public static MasterDataTables LoadDefaultTables() =>
            Parse(Resources.Load<TextAsset>(DefaultResourcePath).text);

        public static MasterDataTables Parse(string json) => JsonUtility.FromJson<MasterDataTables>(json);
    }
}
