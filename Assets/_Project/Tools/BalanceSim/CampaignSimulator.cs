using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Game.Domain;

namespace Game.BalanceSim
{
    public enum BotKind
    {
        Click,
        Idle
    }

    public sealed class CampaignResult
    {
        public List<RunResult> Runs { get; } = new List<RunResult>();
        /// <summary>프로그램 id → 설치한 판 번호.</summary>
        public Dictionary<string, int> InstalledAt { get; } = new Dictionary<string, int>();
        public int LastSkillAt { get; set; }
        public bool ReachedEnding { get; set; }
        /// <summary>증강 선택 4초, 로비 20초로 어림한 플레이 시간.</summary>
        public double PlayMinutes => Runs.Sum(run => run.Seconds + run.Level * 4 + 20) / 60;
    }

    /// <summary>봇이 빈 계정으로 시작해 엔딩까지 판과 구매를 반복한다.</summary>
    public static class CampaignSimulator
    {
        public const int MaxRuns = 60;

        // 스킬 비용이 다음 프로그램 비용의 이 비율을 넘으면 사지 않고 모은다
        private const double MaxSkillCostRatio = 0.5;

        public static CampaignResult[] RunMany(MasterData data, BotKind bot, int count)
        {
            var results = new CampaignResult[count];
            Parallel.For(0, count, i => results[i] = Run(data, bot, (ulong)i + 1));
            return results;
        }

        public static CampaignResult Run(MasterData data, BotKind bot, ulong seed)
        {
            var progress = new PlayerProgress();
            var result = new CampaignResult();

            for (var run = 1; run <= MaxRuns && !result.ReachedEnding; run++)
            {
                var folder = PickBestFolder(data, progress, bot, seed * 100_000 + (ulong)run);
                var runResult = PlayRun(data, progress, bot, folder, seed * 1_000 + (ulong)run);
                result.Runs.Add(runResult);
                progress.AddStorage(runResult.Reward);
                Shop(data, progress, bot, result, run);
                result.ReachedEnding = progress.NextProgram(data) == null;
            }

            return result;
        }

        public static RunResult PlayRun(MasterData data, PlayerProgress progress, BotKind kind, string folder, ulong seed)
        {
            var run = new RunSimulation(data, new RunSetup(folder, progress.CreateStats(data), progress.Programs, seed));
            var bot = kind == BotKind.Click ? (Bot)new ClickBot() : new IdleBot();

            while (run.Phase != RunPhase.Finished)
            {
                if (run.Phase == RunPhase.ChoosingAugment) run.ChooseAugment(bot.ChooseAugment(run.AugmentChoices));
                else run.Step(bot.Decide(run));
            }

            return run.CreateResult();
        }

        // 플레이어는 어느 폴더가 이득인지 금방 알아낸다고 보고, 한 판씩 미리 돌려 고른다
        private static string PickBestFolder(MasterData data, PlayerProgress progress, BotKind bot, ulong seed)
        {
            var unlocked = data.Folders.Where(folder => progress.IsUnlocked(folder.requiredProgram)).ToArray();
            if (unlocked.Length == 1) return unlocked[0].id;
            return unlocked.OrderByDescending(folder => PlayRun(data, progress, bot, folder.id, seed).Reward).First().id;
        }

        private static void Shop(MasterData data, PlayerProgress progress, BotKind bot, CampaignResult result, int run)
        {
            var branches = bot == BotKind.Click
                ? new[] { "Click", "System", "Crash", "Time", "Auto" }
                : new[] { "Auto", "System", "Crash", "Time", "Click" };

            while (true)
            {
                var program = progress.NextProgram(data);
                if (program == null) return;
                if (progress.TryInstallProgram(data, program.id))
                {
                    result.InstalledAt[program.id] = run;
                    continue;
                }

                // 싼 노드부터 사되, 자기 빌드가 아닌 갈래는 비싸게 친다
                var skill = data.SkillNodes
                    .Where(node => progress.IsSkillOpen(data, node))
                    .Select(node => (Node: node, Cost: progress.SkillCost(data, node), Weight: 1 + Array.IndexOf(branches, node.branch) * 0.6))
                    .Where(entry => entry.Cost <= progress.Storage && entry.Cost <= program.cost * MaxSkillCostRatio)
                    .OrderBy(entry => entry.Cost * entry.Weight)
                    .Select(entry => entry.Node)
                    .FirstOrDefault();

                if (skill == null) return;
                progress.TryBuySkill(data, skill.id);
                result.LastSkillAt = run;
            }
        }
    }
}
