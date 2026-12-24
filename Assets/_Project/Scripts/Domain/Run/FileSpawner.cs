using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>무엇이 어디에 나올지 정한다. 아이콘은 빈 칸에 놓이고, 팝업은 칸과 상관없이 위에 뜬다.</summary>
    internal sealed class FileSpawner
    {
        private const double IconSize = 0.8; // 한 칸 안에서 아이콘이 차지하는 크기

        private readonly MasterData _data;
        private readonly FolderData _folder;
        private readonly SeededRandom _random;
        private readonly List<(FileKind Kind, double Weight)> _table = new List<(FileKind, double)>();
        private readonly bool[,] _occupied;
        private readonly double _totalWeight;
        private readonly double _goldenChance;
        private int _nextId;
        private int _popupCount;

        public FileSpawner(MasterData data, RunSetup setup, SeededRandom random)
        {
            _data = data;
            _folder = data.Folder(setup.FolderId);
            _random = random;
            _goldenChance = setup.Stats[StatId.GoldenFileChance];
            _occupied = new bool[data.Config.gridWidth, data.Config.gridHeight];

            var programs = new HashSet<string>(setup.Programs);
            foreach (var spawn in _folder.spawns)
            {
                var kind = MasterData.ParseEnum<FileKind>(spawn.file);
                var required = data.File(kind).requiredProgram;
                if (!string.IsNullOrEmpty(required) && !programs.Contains(required)) continue;

                var weight = kind == FileKind.Clock ? spawn.weight * setup.Stats[StatId.ClockSpawnRate] : spawn.weight;
                _table.Add((kind, weight));
                _totalWeight += weight;
            }
        }

        /// <returns>놓을 자리가 없으면 null.</returns>
        public RunFile SpawnRandom()
        {
            var kind = PickKind();
            if (kind == FileKind.Popup && _popupCount >= _data.Config.maxPopups) kind = FileKind.Normal;
            if (kind == FileKind.Popup) return CreatePopup();

            return SpawnIcon(kind, null) ?? SpawnIcon(FileKind.Normal, null);
        }

        /// <summary>지정한 위치에서 가장 가까운 빈 칸에 일반 파일을 놓는다.</summary>
        public RunFile SpawnNormalNear(double x, double y) => SpawnIcon(FileKind.Normal, (x, y));

        public void Release(RunFile file)
        {
            if (file.Kind == FileKind.Popup) _popupCount--;
            else SetOccupied(file, false);
        }

        private FileKind PickKind()
        {
            var roll = _random.NextDouble() * _totalWeight;
            foreach (var (kind, weight) in _table)
            {
                roll -= weight;
                if (roll < 0) return kind;
            }

            return _table[_table.Count - 1].Kind;
        }

        private RunFile CreatePopup()
        {
            var type = _data.File(FileKind.Popup);
            var x = _random.Range(type.width / 2.0, _data.Config.gridWidth - type.width / 2.0);
            var y = _random.Range(type.height / 2.0, _data.Config.gridHeight - type.height / 2.0);
            _popupCount++;
            return Create(FileKind.Popup, type, x, y, type.width, type.height);
        }

        private RunFile SpawnIcon(FileKind kind, (double X, double Y)? near)
        {
            var type = _data.File(kind);
            if (!TryFindCell(type, near, out var cellX, out var cellY)) return null;

            var margin = 1 - IconSize;
            var file = Create(kind, type, cellX + type.width / 2.0, cellY + type.height / 2.0,
                type.width - margin, type.height - margin);
            SetOccupied(file, true);
            return file;
        }

        private bool TryFindCell(FileTypeData type, (double X, double Y)? near, out int foundX, out int foundY)
        {
            foundX = foundY = -1;
            var freeCount = 0;
            var bestDistance = double.MaxValue;

            for (var x = 0; x <= _data.Config.gridWidth - type.width; x++)
            for (var y = 0; y <= _data.Config.gridHeight - type.height; y++)
            {
                if (!IsFree(x, y, type)) continue;

                bool better;
                if (near.HasValue)
                {
                    var dx = x + type.width / 2.0 - near.Value.X;
                    var dy = y + type.height / 2.0 - near.Value.Y;
                    var distance = dx * dx + dy * dy;
                    better = distance < bestDistance;
                    if (better) bestDistance = distance;
                }
                else
                {
                    // 빈 칸을 목록으로 만들지 않고 균등하게 하나 고른다 (reservoir sampling)
                    better = _random.NextInt(++freeCount) == 0;
                }

                if (!better) continue;
                foundX = x;
                foundY = y;
            }

            return foundX >= 0;
        }

        private bool IsFree(int cellX, int cellY, FileTypeData type)
        {
            for (var x = cellX; x < cellX + type.width; x++)
            for (var y = cellY; y < cellY + type.height; y++)
                if (_occupied[x, y]) return false;
            return true;
        }

        private void SetOccupied(RunFile file, bool value)
        {
            var type = _data.File(file.Kind);
            var left = (int)Math.Round(file.X - type.width / 2.0);
            var bottom = (int)Math.Round(file.Y - type.height / 2.0);
            for (var x = left; x < left + type.width; x++)
            for (var y = bottom; y < bottom + type.height; y++)
                _occupied[x, y] = value;
        }

        private RunFile Create(FileKind kind, FileTypeData type, double x, double y, double width, double height)
        {
            var hp = _data.Config.baseFileHp * type.hp * _folder.hpMultiplier;
            var reward = _data.Config.baseFileReward * type.reward * _folder.rewardMultiplier;
            var isGolden = kind == FileKind.Normal && _goldenChance > 0 && _random.NextDouble() < _goldenChance;
            if (isGolden) reward *= _data.Config.goldenRewardRatio;
            return new RunFile(_nextId++, kind, x, y, width, height, hp, reward, isGolden);
        }
    }
}
