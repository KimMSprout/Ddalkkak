using System;

namespace Game.Domain
{
    public enum StatId
    {
        ClickDamage,
        CritChance,
        CritMultiplier,
        DoubleClickChance,
        ClickRamp,
        AutoDamage,
        AutoInterval,
        AutoRadius, // 클릭도 같은 반경을 쓴다. DB에 저장된 이름이라 그대로 둔다
        HelperCursors,
        RunSeconds,
        ClockSpawnRate,
        ClockSeconds,
        LevelUpSeconds,
        ChainDamageRatio,
        PopupBonus,
        DogBiteRate, // 길잡이 강아지가 1초에 무는 횟수. 0이면 강아지가 없다
        StaticChance,
        GoldenFileChance,
        BlueScreenDamage, // 아래 세 피해는 클릭 피해와 자동 피해의 합에 곱하는 배율. 0이면 스킬이 없다
        BinDamage,
        DefragDamage,
        CardChance, // 치명타가 났을 때 카드가 쏟아질 확률
        MineChance // 부서진 파일이 지뢰를 남길 확률
    }

    public enum StatOp
    {
        Add,
        Percent,
        Multiply
    }

    /// <summary>한 플레이어의 모든 스탯. 스킬 노드와 증강이 같은 방식으로 적용된다.</summary>
    public sealed class StatSheet
    {
        private readonly Stat[] _stats;

        private StatSheet(Stat[] stats)
        {
            _stats = stats;
        }

        public double this[StatId id] => _stats[(int)id].Value;

        public static StatSheet CreateBase(GameConfig config)
        {
            var stats = new Stat[Enum.GetValues(typeof(StatId)).Length];
            for (var i = 0; i < stats.Length; i++) stats[i] = new Stat(0);

            stats[(int)StatId.ClickDamage] = new Stat(config.clickDamage);
            stats[(int)StatId.CritChance] = new Stat(config.critChance);
            stats[(int)StatId.CritMultiplier] = new Stat(config.critMultiplier);
            stats[(int)StatId.AutoDamage] = new Stat(config.autoDamage);
            stats[(int)StatId.AutoInterval] = new Stat(config.autoInterval);
            stats[(int)StatId.AutoRadius] = new Stat(config.autoRadius);
            stats[(int)StatId.RunSeconds] = new Stat(config.runSeconds);
            stats[(int)StatId.ClockSpawnRate] = new Stat(1);
            stats[(int)StatId.ClockSeconds] = new Stat(config.clockSeconds);
            return new StatSheet(stats);
        }

        public Stat Get(StatId id) => _stats[(int)id];

        public void Apply(StatId id, StatOp op, double value)
        {
            var stat = _stats[(int)id];
            _stats[(int)id] = op switch
            {
                StatOp.Add => stat.Add(value),
                StatOp.Percent => stat.AddPercent(value),
                StatOp.Multiply => stat.Multiply(value),
                _ => throw new ArgumentOutOfRangeException(nameof(op))
            };
        }

        public StatSheet Clone() => new StatSheet((Stat[])_stats.Clone());
    }
}
