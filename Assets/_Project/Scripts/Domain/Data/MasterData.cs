using System;
using System.Collections.Generic;
using System.Linq;

namespace Game.Domain
{
    /// <summary>검증을 마친 기획 데이터. 잘못된 데이터는 게임 중이 아니라 만들 때 예외로 드러난다.</summary>
    public sealed class MasterData
    {
        public const string SkillStart = "start";

        private readonly Dictionary<string, HashSet<string>> _neighbors = new Dictionary<string, HashSet<string>>();
        private readonly Dictionary<FileKind, FileTypeData> _files = new Dictionary<FileKind, FileTypeData>();
        private readonly Dictionary<string, FolderData> _folders;
        private readonly Dictionary<string, SkillNodeData> _skillNodes;
        private readonly Dictionary<string, ProgramData> _programs;

        public MasterData(MasterDataTables tables)
        {
            Config = tables.config;
            Folders = tables.folders;
            Augments = tables.augments;
            SkillNodes = tables.skillNodes;
            Programs = tables.programs.OrderBy(program => program.order).ToArray();

            foreach (var file in tables.files) _files.Add(ParseEnum<FileKind>(file.id), file);
            _folders = Folders.ToDictionary(folder => folder.id);
            _skillNodes = SkillNodes.ToDictionary(node => node.id);
            _programs = Programs.ToDictionary(program => program.id);

            foreach (var node in SkillNodes) _neighbors[node.id] = new HashSet<string>();
            foreach (var node in SkillNodes)
            {
                foreach (var link in node.links.Where(link => link != SkillStart))
                {
                    Require(_skillNodes.ContainsKey(link), $"스킬 {node.id}이(가) 없는 노드 '{link}'에 이어져 있습니다");
                    _neighbors[node.id].Add(link);
                    _neighbors[link].Add(node.id);
                }
            }

            Validate();
        }

        public GameConfig Config { get; }
        public IReadOnlyList<FolderData> Folders { get; }
        public IReadOnlyList<AugmentData> Augments { get; }
        public IReadOnlyList<SkillNodeData> SkillNodes { get; }
        public IReadOnlyList<ProgramData> Programs { get; }

        public FileTypeData File(FileKind kind) => _files[kind];
        public FolderData Folder(string id) => _folders[id];
        public SkillNodeData SkillNode(string id) => _skillNodes[id];
        /// <summary>트리에서 선으로 이어진 노드들. 방향은 없다.</summary>
        public IReadOnlyCollection<string> SkillNeighbors(string id) => _neighbors[id];
        public ProgramData Program(string id) => _programs[id];

        public static T ParseEnum<T>(string name) where T : struct, Enum
        {
            if (Enum.TryParse<T>(name, out var value) && Enum.IsDefined(typeof(T), value)) return value;
            throw new ArgumentException($"기획 데이터에 알 수 없는 {typeof(T).Name} 값이 있습니다: '{name}'");
        }

        private void Validate()
        {
            foreach (FileKind kind in Enum.GetValues(typeof(FileKind)))
            {
                Require(_files.ContainsKey(kind), $"파일 종류 {kind}가 없습니다");
                RequireProgram(_files[kind].requiredProgram);
            }

            foreach (var folder in Folders)
            {
                RequireProgram(folder.requiredProgram);
                Require(folder.spawnInterval > 0, $"폴더 {folder.id}의 등장 간격은 0보다 커야 합니다");
                foreach (var spawn in folder.spawns) ParseEnum<FileKind>(spawn.file);
            }

            foreach (var augment in Augments) RequireStat(augment.stat, augment.op);

            foreach (var node in SkillNodes) RequireStat(node.stat, node.op);
            RequireReachableSkills();
        }

        private void RequireReachableSkills()
        {
            var reached = new HashSet<string>(SkillNodes.Where(node => node.links.Contains(SkillStart)).Select(node => node.id));
            var queue = new Queue<string>(reached);
            while (queue.Count > 0)
            {
                foreach (var next in _neighbors[queue.Dequeue()])
                {
                    if (reached.Add(next)) queue.Enqueue(next);
                }
            }

            foreach (var node in SkillNodes) Require(reached.Contains(node.id), $"스킬 {node.id}에 닿을 길이 없습니다");
        }

        private void RequireProgram(string id) =>
            Require(string.IsNullOrEmpty(id) || _programs.ContainsKey(id), $"프로그램 '{id}'이(가) 없습니다");

        private static void RequireStat(string stat, string op)
        {
            ParseEnum<StatId>(stat);
            ParseEnum<StatOp>(op);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new ArgumentException("기획 데이터 오류: " + message);
        }
    }
}
