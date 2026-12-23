using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Game.Domain;
using Game.Infrastructure;
using UnityEditor;
using UnityEngine;

namespace Game.BalanceSim
{
    public static class BalanceReport
    {
        private const int CampaignCount = 48;

        [MenuItem("Ddalkkak/밸런스 시뮬레이션")]
        private static void LogReport()
        {
            var data = new MasterData(MasterDataJson.LoadDefaultTables());
            Debug.Log(Create(data, CampaignCount));
        }

        public static string Create(MasterData data, int count)
        {
            var text = new StringBuilder();
            foreach (BotKind bot in Enum.GetValues(typeof(BotKind)))
                text.AppendLine(Summarize(bot, data, CampaignSimulator.RunMany(data, bot, count)));
            return text.ToString();
        }

        public static double Median(IEnumerable<int> values)
        {
            var sorted = values.OrderBy(value => value).ToArray();
            var middle = sorted.Length / 2;
            return sorted.Length % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2.0;
        }

        private static string Summarize(BotKind bot, MasterData data, CampaignResult[] results)
        {
            var runs = results.SelectMany(result => result.Runs).ToArray();
            var installs = data.Programs.Select(program =>
                $"{program.displayName} {Median(results.Select(r => r.InstalledAt.TryGetValue(program.id, out var at) ? at : int.MaxValue))}");

            return $"[{bot}] 엔딩 도달 {results.Count(r => r.ReachedEnding)}/{results.Length}, " +
                   $"판 수 중앙값 {Median(results.Select(r => r.Runs.Count))} ({results.Min(r => r.Runs.Count)}~{results.Max(r => r.Runs.Count)}), " +
                   $"{results.Average(r => r.PlayMinutes):F0}분\n" +
                   $"  첫 판: 파일 {results.Average(r => r.Runs[0].DestroyedFiles):F0}개, 레벨업 {results.Average(r => r.Runs[0].Level):F1}번\n" +
                   $"  전체 판 평균: 레벨업 {runs.Average(r => r.Level):F1}번, {runs.Average(r => r.Seconds):F0}초\n" +
                   $"  설치한 판: {string.Join(", ", installs)}\n" +
                   $"  마지막 스킬 구매: {Median(results.Select(r => r.LastSkillAt))}판\n" +
                   $"  폴더별 평균 용량: {string.Join(", ", runs.GroupBy(r => r.FolderId).Select(g => $"{g.Key} {g.Average(r => r.Reward):F0}"))}";
        }
    }
}
