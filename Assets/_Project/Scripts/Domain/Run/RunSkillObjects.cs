using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>카드 폭포의 카드 한 장. 통통 튀며 지나간 파일에 한 번씩 피해를 준다.</summary>
    public sealed class RunCard
    {
        internal RunCard(int id, double x, double y, double velocityX, double velocityY)
        {
            Id = id;
            X = x;
            Y = y;
            VelocityX = velocityX;
            VelocityY = velocityY;
        }

        public int Id { get; }
        public double X { get; internal set; }
        public double Y { get; internal set; }

        internal double VelocityX { get; }
        internal double VelocityY { get; set; }
        internal HashSet<int> HitFiles { get; } = new HashSet<int>();
    }

    /// <summary>부서진 파일 자리에 남은 지뢰.</summary>
    public sealed class RunMine
    {
        internal RunMine(int id, double x, double y, double fuse)
        {
            Id = id;
            X = x;
            Y = y;
            Fuse = fuse;
        }

        public int Id { get; }
        public double X { get; }
        public double Y { get; }
        /// <summary>터질 때까지 남은 초.</summary>
        public double Fuse { get; internal set; }
    }
}
