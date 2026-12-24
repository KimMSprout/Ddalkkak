using System;
using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>
    /// 한 판의 시뮬레이션. Step을 고정 틱으로 부르며, 같은 RunSetup과 입력이면 항상 같은 결과가 나온다.
    /// </summary>
    public sealed class RunSimulation
    {
        public const double TickSeconds = 1.0 / 60;

        private readonly MasterData _data;
        private readonly GameConfig _config;
        private readonly RunSetup _setup;
        private readonly SeededRandom _random;
        private readonly FileSpawner _spawner;
        private readonly double _spawnInterval;
        private readonly List<RunFile> _files = new List<RunFile>();
        private readonly List<RunEvent> _events = new List<RunEvent>();
        private readonly List<AugmentData> _choices = new List<AugmentData>();
        private readonly Dictionary<string, int> _augmentStacks = new Dictionary<string, int>();

        private double _spawnTimer;
        private double _autoTimer;
        private double _reward;
        private int _clickStreak;
        private double _sinceLastClick;

        public RunSimulation(MasterData data, RunSetup setup)
        {
            _data = data;
            _config = data.Config;
            _setup = setup;
            _random = new SeededRandom(setup.Seed);
            _spawner = new FileSpawner(data, setup, _random);
            _spawnInterval = data.Folder(setup.FolderId).spawnInterval;

            Stats = setup.Stats.Clone();
            RemainingSeconds = Stats[StatId.RunSeconds];
            CursorX = _config.gridWidth / 2.0;
            CursorY = _config.gridHeight / 2.0;

            for (var i = 0; i < _config.maxFiles; i++) AddFile(_spawner.SpawnRandom());
        }

        public RunPhase Phase { get; private set; } = RunPhase.Playing;
        public StatSheet Stats { get; }
        public IReadOnlyList<RunFile> Files => _files;
        /// <summary>마지막 Step에서 일어난 일. 첫 Step 전에는 처음 깔린 파일이 들어 있다.</summary>
        public IReadOnlyList<RunEvent> Events => _events;
        public IReadOnlyList<AugmentData> AugmentChoices => _choices;
        public IReadOnlyDictionary<string, int> AugmentStacks => _augmentStacks;

        public double RemainingSeconds { get; private set; }
        public double ElapsedSeconds { get; private set; }
        public double ExtraSeconds { get; private set; }
        public int DestroyedFiles { get; private set; }
        public int Level { get; private set; }
        public int Experience { get; private set; }
        public int RequiredExperience => (int)Math.Ceiling(_config.levelBaseFiles * Math.Pow(_config.levelGrowth, Level));
        public long Reward => (long)Math.Round(_reward);
        public double CursorX { get; private set; }
        public double CursorY { get; private set; }
        public int HelperCount => (int)Stats[StatId.HelperCursors];

        public void Step(RunInput input)
        {
            if (Phase != RunPhase.Playing) return;

            _events.Clear();
            CursorX = Math.Clamp(input.CursorX, 0, _config.gridWidth);
            CursorY = Math.Clamp(input.CursorY, 0, _config.gridHeight);
            ElapsedSeconds += TickSeconds;
            RemainingSeconds -= TickSeconds;

            UpdateSpawning();
            UpdateViruses();
            UpdateAutoDamage();
            UpdateClick(input.Click);
            _files.RemoveAll(file => !file.IsAlive);
            UpdateLevel();

            if (Phase == RunPhase.Playing && RemainingSeconds <= 0)
            {
                RemainingSeconds = 0;
                Phase = RunPhase.Finished;
            }
        }

        /// <summary>제한 시간이 남았어도 판을 끝낸다. 그때까지 얻은 것은 결과에 그대로 남는다.</summary>
        public void Quit()
        {
            if (Phase != RunPhase.Playing) throw new InvalidOperationException("플레이 중이 아닙니다.");
            Phase = RunPhase.Finished;
        }

        public void ChooseAugment(int index)
        {
            if (Phase != RunPhase.ChoosingAugment) throw new InvalidOperationException("증강을 고르는 중이 아닙니다.");

            var augment = _choices[index];
            _augmentStacks.TryGetValue(augment.id, out var stacks);
            _augmentStacks[augment.id] = stacks + 1;
            Stats.Apply(MasterData.ParseEnum<StatId>(augment.stat), MasterData.ParseEnum<StatOp>(augment.op), augment.value);

            _choices.Clear();
            Phase = RunPhase.Playing;
        }

        public RunResult CreateResult()
        {
            if (Phase != RunPhase.Finished) throw new InvalidOperationException("판이 아직 끝나지 않았습니다.");
            return new RunResult(_setup.FolderId, Reward, DestroyedFiles, Level, ElapsedSeconds);
        }

        /// <summary>보조 커서는 피해 반경 바로 바깥을 돈다.</summary>
        public (double X, double Y) GetHelperPosition(int index)
        {
            var angle = ElapsedSeconds * 2 + index * 2 * Math.PI / HelperCount;
            var distance = Stats[StatId.AutoRadius] + _config.helperRadius;
            return (CursorX + Math.Cos(angle) * distance, CursorY + Math.Sin(angle) * distance);
        }

        /// <summary>파일의 중심이 팝업에 가려졌는지. 가려진 파일은 클릭할 수 없다.</summary>
        public bool IsCovered(RunFile file)
        {
            foreach (var popup in _files)
            {
                if (popup.Kind != FileKind.Popup || !popup.IsAlive || !popup.Contains(file.X, file.Y)) continue;
                if (file.Kind != FileKind.Popup || popup.Id > file.Id) return true; // 나중에 뜬 팝업이 맨 위
            }

            return false;
        }

        private void UpdateSpawning()
        {
            _spawnTimer += TickSeconds;
            if (_spawnTimer < _spawnInterval) return;

            _spawnTimer -= _spawnInterval;
            if (_files.Count < _config.maxFiles) AddFile(_spawner.SpawnRandom());
        }

        private void UpdateViruses()
        {
            foreach (var virus in _files)
            {
                if (virus.Kind != FileKind.Virus) continue;

                virus.InfectionTimer += TickSeconds;
                if (virus.InfectionTimer < _config.virusInterval) continue;

                virus.InfectionTimer -= _config.virusInterval;
                var target = PickInfectionTarget(virus);
                if (target == null) continue;

                target.Infect(_config.infectedHpRatio);
                _events.Add(new RunEvent(RunEventType.FileInfected, target, 0));
            }
        }

        private RunFile PickInfectionTarget(RunFile virus)
        {
            RunFile picked = null;
            var count = 0;
            foreach (var file in _files)
            {
                if (file.Kind == FileKind.Virus || file.IsInfected) continue;

                var dx = file.X - virus.X;
                var dy = file.Y - virus.Y;
                if (dx * dx + dy * dy > _config.virusRange * _config.virusRange) continue;
                if (_random.NextInt(++count) == 0) picked = file;
            }

            return picked;
        }

        private void UpdateAutoDamage()
        {
            _autoTimer += TickSeconds;
            var interval = Stats[StatId.AutoInterval];
            if (_autoTimer < interval) return;

            _autoTimer -= interval;
            var damage = Stats[StatId.AutoDamage];
            DamageArea(CursorX, CursorY, Stats[StatId.AutoRadius], damage, 0);

            for (var i = 0; i < HelperCount; i++)
            {
                var (x, y) = GetHelperPosition(i);
                DamageArea(x, y, _config.helperRadius, damage * _config.helperDamageRatio, 0);
            }
        }

        private void UpdateClick(bool click)
        {
            _sinceLastClick += TickSeconds;
            if (_sinceLastClick > _config.rampResetSeconds) _clickStreak = 0;
            if (!click) return;

            // 자동 피해와 같은 원을 쓴다. 때리는 도중에 압축 파일에서 나온 파일은 이번 클릭을 받지 않는다
            var radius = Stats[StatId.AutoRadius];
            var targets = _files.FindAll(file => file.IsAlive && file.Overlaps(CursorX, CursorY, radius) && !IsCovered(file));
            if (targets.Count == 0) return;

            _sinceLastClick = 0;
            _clickStreak++;
            var hits = _random.NextDouble() < Stats[StatId.DoubleClickChance] ? 2 : 1;
            foreach (var target in targets)
            {
                for (var i = 0; i < hits && target.IsAlive; i++) HitByClick(target);
            }
        }

        private void HitByClick(RunFile target)
        {
            var ramp = Math.Min(_clickStreak * _config.rampPerClick, _config.rampMax) * Stats[StatId.ClickRamp];
            var damage = Stats.Get(StatId.ClickDamage).AddPercent(ramp).Value;
            var isCritical = _random.NextDouble() < Stats[StatId.CritChance];
            if (isCritical) damage *= Stats[StatId.CritMultiplier];
            Damage(target, damage, 0, isCritical, true);
        }

        private void DamageArea(double x, double y, double radius, double damage, int chainDepth)
        {
            // 도중에 압축 파일에서 나온 파일은 이번 피해를 받지 않는다
            var count = _files.Count;
            for (var i = 0; i < count; i++)
            {
                var file = _files[i];
                if (file.IsAlive && !file.ClickOnly && file.Overlaps(x, y, radius)) Damage(file, damage, chainDepth);
            }
        }

        private void Damage(RunFile file, double damage, int chainDepth, bool isCritical = false, bool isClick = false)
        {
            if (file.Kind == FileKind.Popup) damage *= 1 + Stats[StatId.PopupBonus];
            file.Hp -= damage;
            _events.Add(new RunEvent(RunEventType.FileDamaged, file, damage, isCritical, isClick));
            if (!file.IsAlive) Destroy(file, chainDepth);
        }

        private void Destroy(RunFile file, int chainDepth)
        {
            _spawner.Release(file);
            var reward = file.Kind == FileKind.Popup ? file.Reward * (1 + Stats[StatId.PopupBonus]) : file.Reward;
            _reward += reward;
            DestroyedFiles++;
            Experience++;
            _events.Add(new RunEvent(RunEventType.FileDestroyed, file, reward));

            if (file.Kind == FileKind.Clock) ExtendTime(Stats[StatId.ClockSeconds]);
            if (file.Kind == FileKind.Zip)
            {
                for (var i = 0; i < _config.zipFileCount; i++) AddFile(_spawner.SpawnNormalNear(file.X, file.Y));
            }

            var chainRatio = Stats[StatId.ChainDamageRatio];
            if (chainRatio > 0 && chainDepth < _config.chainMaxDepth)
                DamageArea(file.X, file.Y, _config.chainRange, file.MaxHp * chainRatio, chainDepth + 1);
        }

        private void UpdateLevel()
        {
            if (Experience < RequiredExperience) return;

            Experience -= RequiredExperience;
            Level++;
            _events.Add(new RunEvent(RunEventType.LevelUp, null, Level));
            ExtendTime(Stats[StatId.LevelUpSeconds]);

            PickAugmentChoices();
            if (_choices.Count > 0) Phase = RunPhase.ChoosingAugment;
        }

        private void PickAugmentChoices()
        {
            var available = new List<AugmentData>();
            foreach (var augment in _data.Augments)
            {
                _augmentStacks.TryGetValue(augment.id, out var stacks);
                if (stacks < _config.augmentMaxStacks) available.Add(augment);
            }

            while (_choices.Count < _config.augmentChoices && available.Count > 0)
            {
                var index = _random.NextInt(available.Count);
                _choices.Add(available[index]);
                available.RemoveAt(index);
            }
        }

        private void ExtendTime(double seconds)
        {
            var added = Math.Min(seconds, _config.maxExtraSeconds - ExtraSeconds);
            if (added <= 0) return;

            ExtraSeconds += added;
            RemainingSeconds += added;
            _events.Add(new RunEvent(RunEventType.TimeExtended, null, added));
        }

        private void AddFile(RunFile file)
        {
            if (file == null) return;
            _files.Add(file);
            _events.Add(new RunEvent(RunEventType.FileSpawned, file, 0));
        }
    }
}
