namespace Game.Domain
{
    /// <summary>
    /// 스킬트리와 증강이 함께 쓰는 유일한 스탯 공식.
    /// 최종값 = (기본값 + 더하기) × (1 + 퍼센트 합) × 곱하기
    /// </summary>
    public readonly struct Stat
    {
        private readonly double _baseValue;
        private readonly double _added;
        private readonly double _percent;
        private readonly double _multiplier;

        public Stat(double baseValue) : this(baseValue, 0, 0, 1) { }

        private Stat(double baseValue, double added, double percent, double multiplier)
        {
            _baseValue = baseValue;
            _added = added;
            _percent = percent;
            _multiplier = multiplier;
        }

        public double Value => (_baseValue + _added) * (1 + _percent) * _multiplier;

        public Stat Add(double amount) => new Stat(_baseValue, _added + amount, _percent, _multiplier);

        /// <param name="ratio">0.2 = +20%</param>
        public Stat AddPercent(double ratio) => new Stat(_baseValue, _added, _percent + ratio, _multiplier);

        public Stat Multiply(double factor) => new Stat(_baseValue, _added, _percent, _multiplier * factor);
    }
}
