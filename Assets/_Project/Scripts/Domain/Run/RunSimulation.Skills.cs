using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>스킬트리의 폭주 갈래: 블루 스크린, 카드 폭포, 휴지통 블랙홀, 지뢰 찾기, 디스크 조각 모음.</summary>
    public sealed partial class RunSimulation
    {
        private readonly List<RunCard> _cards = new List<RunCard>();
        private readonly List<RunMine> _mines = new List<RunMine>();
        private readonly HashSet<int> _defragmented = new HashSet<int>();
        private int _nextSkillObjectId;
        private bool _isCrashing;
        private double _binTimer;
        private double _defragTimer;

        public IReadOnlyList<RunCard> Cards => _cards;
        public IReadOnlyList<RunMine> Mines => _mines;

        public bool HasBlueScreen => Stats[StatId.BlueScreenDamage] > 0;
        /// <summary>마지막 블루 스크린 뒤로 부순 파일 수. 가득 차고 부술 파일이 충분히 있으면 터진다.</summary>
        public int BlueScreenCharge { get; private set; }

        public int BlueScreenRequired => _config.blueScreenFiles;

        public bool IsDefragmenting { get; private set; }
        /// <summary>조각 모음 막대의 위치. Y는 훑는 띠의 가운데다.</summary>
        public double DefragX { get; private set; }
        public double DefragY { get; private set; }

        // 클릭과 자동 중 어느 쪽을 키웠든 함께 세지도록 둘을 더한다
        private double AttackPower => Stats[StatId.ClickDamage] + Stats[StatId.AutoDamage];

        /// <summary>게이지가 차면 화면을 띄우는 한 틱을 따로 쓴다. 시간은 흐르지 않고, 파일은 다음 틱에 부서진다.</summary>
        private bool TryStartBlueScreen()
        {
            if (!HasBlueScreen || _isCrashing || BlueScreenCharge < _config.blueScreenFiles) return false;

            var targets = 0;
            foreach (var file in _files)
            {
                if (!file.ClickOnly) targets++;
            }

            if (targets < _config.blueScreenMinTargets) return false; // 빈 바탕화면에서 헛되이 터지지 않게 기다린다

            BlueScreenCharge = 0;
            _isCrashing = true;
            _events.Add(new RunEvent(RunEventType.BlueScreen, CursorX, CursorY, targets));
            return true;
        }

        private void UpdateBlueScreen()
        {
            if (!_isCrashing) return;

            _isCrashing = false;
            var damage = AttackPower * Stats[StatId.BlueScreenDamage];
            foreach (var file in _files.FindAll(file => !file.ClickOnly))
            {
                if (file.IsAlive) Damage(file, damage, 0);
            }
        }

        private void LaunchCards()
        {
            var chance = Stats[StatId.CardChance];
            if (chance <= 0 || _cards.Count + _config.cardCount > _config.cardMax || _random.NextDouble() >= chance) return;

            for (var i = 0; i < _config.cardCount; i++)
            {
                var direction = i % 2 == 0 ? 1 : -1;
                _cards.Add(new RunCard(_nextSkillObjectId++, CursorX, CursorY, direction * _random.Range(3, 8), _random.Range(3, 9)));
            }
        }

        private void UpdateCards()
        {
            if (_cards.Count == 0) return;

            var damage = Stats[StatId.ClickDamage] * _config.cardDamageRatio;
            foreach (var card in _cards)
            {
                card.VelocityY -= _config.cardGravity * TickSeconds;
                card.X += card.VelocityX * TickSeconds;
                card.Y += card.VelocityY * TickSeconds;
                if (card.Y < _config.cardRadius && card.VelocityY < 0)
                {
                    card.Y = _config.cardRadius;
                    card.VelocityY *= -_config.cardBounce;
                }

                // 매 틱 도는 곳이라 목록을 새로 만들지 않는다. 도중에 생긴 파일은 다음 틱부터 맞는다
                var count = _files.Count;
                for (var i = 0; i < count; i++)
                {
                    var file = _files[i];
                    if (!file.IsAlive || file.ClickOnly || !file.Overlaps(card.X, card.Y, _config.cardRadius)) continue;
                    if (card.HitFiles.Add(file.Id)) Damage(file, damage, 0);
                }
            }

            _cards.RemoveAll(card => card.X < -_config.cardRadius || card.X > _config.gridWidth + _config.cardRadius);
        }

        private void DropMine(RunFile file)
        {
            var chance = Stats[StatId.MineChance];
            if (chance <= 0 || _mines.Count >= _config.mineMax || _random.NextDouble() >= chance) return;
            _mines.Add(new RunMine(_nextSkillObjectId++, file.X, file.Y, _config.mineFuseSeconds));
        }

        private void UpdateMines()
        {
            if (_mines.Count == 0) return;

            foreach (var mine in _mines) mine.Fuse -= TickSeconds;
            // 폭발로 부서진 파일이 새 지뢰를 남길 수 있으므로 터질 것을 먼저 떼어 낸다
            var exploding = _mines.FindAll(mine => mine.Fuse <= 0);
            _mines.RemoveAll(mine => mine.Fuse <= 0);
            foreach (var mine in exploding)
            {
                var hits = _files.FindAll(file => file.IsAlive && !file.ClickOnly && file.Overlaps(mine.X, mine.Y, _config.mineRadius)).Count;
                _events.Add(new RunEvent(RunEventType.MineExploded, mine.X, mine.Y, hits));
                DamageArea(mine.X, mine.Y, _config.mineRadius, AttackPower * _config.mineDamageRatio, 0);
            }
        }

        /// <summary>파일이 가장 몰린 곳에 휴지통이 열려 가까운 파일부터 삼킨다.</summary>
        private void UpdateBin()
        {
            var ratio = Stats[StatId.BinDamage];
            if (ratio <= 0) return;

            _binTimer += TickSeconds;
            if (_binTimer < _config.binInterval) return;

            var swallowed = FindBinTargets(out var x, out var y);
            if (swallowed.Count == 0) return;

            _binTimer = 0;
            _events.Add(new RunEvent(RunEventType.BinOpened, x, y, swallowed.Count));
            foreach (var file in swallowed)
            {
                if (!file.IsAlive) continue; // 연쇄 삭제로 먼저 부서졌다
                _events.Add(new RunEvent(RunEventType.BinSwallowed, file, 0));
                Damage(file, AttackPower * ratio, 0);
            }
        }

        private List<RunFile> FindBinTargets(out double x, out double y)
        {
            var best = new List<RunFile>();
            x = y = 0;
            foreach (var center in _files)
            {
                if (!CanSwallow(center)) continue;

                var near = _files.FindAll(file => CanSwallow(file) && SquaredDistance(file, center.X, center.Y) <= _config.binRange * _config.binRange);
                if (near.Count <= best.Count) continue;
                best = near;
                x = center.X;
                y = center.Y;
            }

            var (binX, binY) = (x, y);
            best.Sort((a, b) =>
            {
                var order = SquaredDistance(a, binX, binY).CompareTo(SquaredDistance(b, binX, binY));
                return order != 0 ? order : a.Id.CompareTo(b.Id); // 거리가 같아도 순서가 늘 같게 한다
            });
            if (best.Count > _config.binTargets) best.RemoveRange(_config.binTargets, best.Count - _config.binTargets);
            return best;
        }

        // 창은 휴지통에 들어가지 않는다
        private static bool CanSwallow(RunFile file) => file.IsAlive && !file.ClickOnly && file.Kind != FileKind.Popup;

        private static double SquaredDistance(RunFile file, double x, double y) =>
            (file.X - x) * (file.X - x) + (file.Y - y) * (file.Y - y);

        /// <summary>막대가 파일이 가장 많은 띠를 왼쪽에서 오른쪽으로 훑는다.</summary>
        private void UpdateDefrag()
        {
            var ratio = Stats[StatId.DefragDamage];
            if (ratio <= 0) return;

            if (!IsDefragmenting)
            {
                _defragTimer += TickSeconds;
                if (_defragTimer < _config.defragInterval) return;

                _defragTimer = 0;
                IsDefragmenting = true;
                DefragX = 0;
                DefragY = FindDefragRow();
                _defragmented.Clear();
            }

            DefragX += _config.gridWidth / _config.defragSeconds * TickSeconds;
            var count = _files.Count;
            for (var i = 0; i < count; i++)
            {
                var file = _files[i];
                if (!file.IsAlive || file.ClickOnly || file.X > DefragX || !IsInDefragRow(file, DefragY)) continue;
                if (_defragmented.Add(file.Id)) Damage(file, AttackPower * ratio, 0);
            }

            if (DefragX >= _config.gridWidth) IsDefragmenting = false;
        }

        private double FindDefragRow()
        {
            var best = -1;
            var bestY = 0.0;
            for (var y = _config.defragHeight / 2; y <= _config.gridHeight - _config.defragHeight / 2; y++)
            {
                var row = y;
                var count = _files.FindAll(file => !file.ClickOnly && IsInDefragRow(file, row)).Count;
                if (count <= best) continue;
                best = count;
                bestY = y;
            }

            return bestY;
        }

        private bool IsInDefragRow(RunFile file, double y) => Math.Abs(file.Y - y) <= _config.defragHeight / 2;
    }
}
