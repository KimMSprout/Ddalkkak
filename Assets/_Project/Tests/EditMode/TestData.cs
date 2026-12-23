using System.Linq;
using Game.Domain;
using Game.Infrastructure;

namespace Game.Tests
{
    internal static class TestData
    {
        public static MasterDataTables LoadTables() => MasterDataJson.LoadDefaultTables();

        /// <summary>바탕화면에 지정한 파일만 나오고 자동 피해가 없는 데이터.</summary>
        public static MasterDataTables OnlyFiles(params FileKind[] kinds)
        {
            var tables = LoadTables();
            tables.config.autoDamage = 0;
            tables.folders[0].spawns = kinds.Select(kind => new SpawnData { file = kind.ToString(), weight = 1 }).ToArray();
            foreach (var file in tables.files) file.requiredProgram = "";
            return tables;
        }

        public static RunSimulation StartRun(MasterDataTables tables, ulong seed = 1)
        {
            var data = new MasterData(tables);
            return new RunSimulation(data, new RunSetup("desktop", StatSheet.CreateBase(data.Config), new string[0], seed));
        }

        /// <summary>증강은 항상 첫 번째를 고르면서 지정한 시간만큼 진행한다.</summary>
        public static void Advance(RunSimulation run, double seconds, double x = 0, double y = 0)
        {
            var end = run.ElapsedSeconds + seconds;
            while (run.Phase != RunPhase.Finished && run.ElapsedSeconds < end)
            {
                if (run.Phase == RunPhase.ChoosingAugment) run.ChooseAugment(0);
                else run.Step(new RunInput(x, y, false));
            }
        }

        public static void ClickUntilDestroyed(RunSimulation run, RunFile file)
        {
            while (file.IsAlive && run.Phase == RunPhase.Playing) run.Step(new RunInput(file.X, file.Y, true));
        }
    }
}
