using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Domain
{
    /// <summary>판 사이에 남는 성장 상태와 구매 규칙. 단위는 MB.</summary>
    public sealed class PlayerProgress
    {
        private readonly HashSet<string> _skills;
        private readonly HashSet<string> _programs;

        public PlayerProgress() : this(0, Array.Empty<string>(), Array.Empty<string>()) { }

        public PlayerProgress(long storage, IEnumerable<string> skills, IEnumerable<string> programs)
        {
            Storage = storage;
            _skills = new HashSet<string>(skills);
            _programs = new HashSet<string>(programs);
        }

        public long Storage { get; private set; }
        public IReadOnlyCollection<string> Skills => _skills;
        public IReadOnlyCollection<string> Programs => _programs;

        public bool HasSkill(string id) => _skills.Contains(id);
        public bool HasProgram(string id) => _programs.Contains(id);

        public bool IsUnlocked(string requiredProgram) =>
            string.IsNullOrEmpty(requiredProgram) || _programs.Contains(requiredProgram);

        public void AddStorage(long amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Storage += amount;
        }

        /// <summary>기본 비용 × 증가율^(갈래에서 이미 찍은 수) × 노드 배율. 소수는 올린다.</summary>
        public long SkillCost(MasterData data, SkillNodeData node)
        {
            var owned = data.SkillNodes.Count(other => other.branch == node.branch && _skills.Contains(other.id));
            return (long)Math.Ceiling(data.Config.skillBaseCost * Math.Pow(data.Config.skillCostGrowth, owned) * node.costMultiplier);
        }

        /// <summary>아직 찍지 않았고, 이어진 노드를 하나 이상 찍어서 살 수 있게 열린 상태.</summary>
        public bool IsSkillOpen(MasterData data, SkillNodeData node) =>
            !_skills.Contains(node.id) &&
            (node.links.Contains(MasterData.SkillStart) || data.SkillNeighbors(node.id).Any(_skills.Contains));

        /// <summary>다음에 설치할 프로그램. 모두 설치했으면 null.</summary>
        public ProgramData NextProgram(MasterData data) =>
            data.Programs.FirstOrDefault(program => !_programs.Contains(program.id));

        public bool TryBuySkill(MasterData data, string id)
        {
            var node = data.SkillNode(id);
            if (!IsSkillOpen(data, node) || !TrySpend(SkillCost(data, node))) return false;

            _skills.Add(id);
            return true;
        }

        public bool TryInstallProgram(MasterData data, string id)
        {
            var program = data.Program(id);
            if (NextProgram(data) != program || !TrySpend(program.cost)) return false;

            _programs.Add(id);
            return true;
        }

        public StatSheet CreateStats(MasterData data)
        {
            var stats = StatSheet.CreateBase(data.Config);
            foreach (var node in data.SkillNodes)
            {
                if (_skills.Contains(node.id))
                    stats.Apply(MasterData.ParseEnum<StatId>(node.stat), MasterData.ParseEnum<StatOp>(node.op), node.value);
            }

            return stats;
        }

        private bool TrySpend(long cost)
        {
            if (Storage < cost) return false;
            Storage -= cost;
            return true;
        }
    }
}
