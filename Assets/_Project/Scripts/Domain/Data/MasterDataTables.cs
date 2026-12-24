using System;

namespace Game.Domain
{
    /// <summary>기획 테이블의 원본 형태. 필드 이름은 default.json, Supabase의 master_data 뷰와 같다.</summary>
    [Serializable]
    public sealed class MasterDataTables
    {
        public GameConfig config;
        public FileTypeData[] files;
        public FolderData[] folders;
        public AugmentData[] augments;
        public SkillNodeData[] skillNodes;
        public ProgramData[] programs;
    }

    /// <summary>거리 단위는 칸, 시간 단위는 초.</summary>
    [Serializable]
    public sealed class GameConfig
    {
        public int gridWidth;
        public int gridHeight;
        public int maxFiles;
        public int maxPopups;
        public double baseFileHp;
        public double baseFileReward;
        public double runSeconds;
        public double maxExtraSeconds;
        public double clickDamage;
        public double critChance;
        public double critMultiplier;
        public double autoDamage;
        public double autoInterval;
        public double autoRadius;
        public double helperDamageRatio;
        public double helperRadius;
        public double clockSeconds;
        public double levelBaseFiles;
        public double levelGrowth;
        public int augmentChoices;
        public int augmentMaxStacks;
        public int zipFileCount;
        public double virusInterval;
        public double virusRange;
        public double infectedHpRatio;
        public double chainRange;
        public int chainMaxDepth;
        public double rampPerClick;
        public double rampMax;
        public double rampResetSeconds;
        public double dogSpeed;
        public double dogBiteRange;
        public double dogDamageRatio;
        public int staticTargets;
        public double staticRange;
        public double staticDamageRatio;
        public double goldenRewardRatio;
        public int blueScreenFiles;
        public int blueScreenMinTargets;
        public int cardCount;
        public int cardMax;
        public double cardRadius;
        public double cardGravity;
        public double cardBounce;
        public double cardDamageRatio;
        public double binInterval;
        public double binRange;
        public int binTargets;
        public int mineMax;
        public double mineFuseSeconds;
        public double mineRadius;
        public double mineDamageRatio;
        public double defragInterval;
        public double defragSeconds;
        public double defragHeight;
        public double skillBaseCost;
        public double skillCostGrowth;
    }

    [Serializable]
    public sealed class FileTypeData
    {
        public string id; // FileKind 이름
        public string displayName;
        public double hp; // baseFileHp에 곱하는 배율
        public double reward; // baseFileReward에 곱하는 배율
        public int width;
        public int height;
        public string requiredProgram; // 비어 있으면 처음부터 등장
    }

    [Serializable]
    public sealed class FolderData
    {
        public string id;
        public string displayName;
        public double hpMultiplier;
        public double rewardMultiplier;
        public double spawnInterval;
        public string requiredProgram;
        public SpawnData[] spawns;
    }

    [Serializable]
    public sealed class SpawnData
    {
        public string file; // FileKind 이름
        public double weight;
    }

    [Serializable]
    public sealed class AugmentData
    {
        public string id;
        public string displayName;
        public string description;
        public string stat; // StatId 이름
        public string op; // StatOp 이름
        public double value;
    }

    [Serializable]
    public sealed class SkillNodeData
    {
        public string id;
        public string branch;
        public int x; // 트리 화면의 격자 위치. 가운데가 (0, 0)
        public int y;
        public string[] links; // 이어진 노드. 하나라도 찍었으면 살 수 있다. "start"는 처음부터 열림
        public string displayName;
        public string stat;
        public string op;
        public double value;
        public double costMultiplier;
    }

    [Serializable]
    public sealed class ProgramData
    {
        public string id;
        public string displayName;
        public string description;
        public int order; // 1부터 차례로 설치한다
        public long cost;
    }
}
