using System;

namespace Game.Domain
{
    /// <summary>바탕화면에 놓인 파일 하나. X, Y는 중심 좌표.</summary>
    public sealed class RunFile
    {
        internal RunFile(int id, FileKind kind, double x, double y, double width, double height, double hp, double reward, bool isGolden)
        {
            Id = id;
            Kind = kind;
            X = x;
            Y = y;
            Width = width;
            Height = height;
            Hp = hp;
            MaxHp = hp;
            Reward = reward;
            IsGolden = isGolden;
        }

        public int Id { get; }
        public FileKind Kind { get; }
        public double X { get; }
        public double Y { get; }
        public double Width { get; }
        public double Height { get; }
        public double Reward { get; }
        /// <summary>용량을 많이 주는 대용량 파일인지. 일반 파일만 될 수 있다.</summary>
        public bool IsGolden { get; }
        public double Hp { get; internal set; }
        public double MaxHp { get; private set; }
        public bool IsInfected { get; private set; }
        public bool IsAlive => Hp > 0;

        internal double InfectionTimer { get; set; }

        /// <summary>암호화 파일은 클릭으로만 부서진다.</summary>
        public bool ClickOnly => Kind == FileKind.Encrypted;

        public bool Contains(double x, double y) =>
            Math.Abs(x - X) <= Width / 2 && Math.Abs(y - Y) <= Height / 2;

        /// <summary>원(중심 x, y)이 파일의 사각형과 겹치는지.</summary>
        public bool Overlaps(double x, double y, double radius)
        {
            var dx = Math.Max(0, Math.Abs(x - X) - Width / 2);
            var dy = Math.Max(0, Math.Abs(y - Y) - Height / 2);
            return dx * dx + dy * dy <= radius * radius;
        }

        internal void Infect(double hpRatio)
        {
            IsInfected = true;
            Hp *= 1 + hpRatio;
            MaxHp *= 1 + hpRatio;
        }
    }
}
