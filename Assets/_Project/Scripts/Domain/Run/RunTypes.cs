using System.Collections.Generic;

namespace Game.Domain
{
    /// <summary>판에 들어갈 때 필요한 모든 것.</summary>
    public sealed class RunSetup
    {
        public RunSetup(string folderId, StatSheet stats, IEnumerable<string> programs, ulong seed)
        {
            FolderId = folderId;
            Stats = stats;
            Programs = new HashSet<string>(programs);
            Seed = seed;
        }

        public string FolderId { get; }
        public StatSheet Stats { get; }
        public IReadOnlyCollection<string> Programs { get; }
        public ulong Seed { get; }
    }

    /// <summary>판이 끝나고 바깥으로 나가는 결과.</summary>
    public sealed class RunResult
    {
        public RunResult(string folderId, long reward, int destroyedFiles, int level, double seconds)
        {
            FolderId = folderId;
            Reward = reward;
            DestroyedFiles = destroyedFiles;
            Level = level;
            Seconds = seconds;
        }

        public string FolderId { get; }
        public long Reward { get; }
        public int DestroyedFiles { get; }
        public int Level { get; }
        public double Seconds { get; }
    }

    public enum RunPhase
    {
        Playing,
        ChoosingAugment,
        Finished
    }

    /// <summary>한 틱의 입력. 좌표 단위는 칸, 원점은 바탕화면 왼쪽 아래.</summary>
    public readonly struct RunInput
    {
        public RunInput(double cursorX, double cursorY, bool click)
        {
            CursorX = cursorX;
            CursorY = cursorY;
            Click = click;
        }

        public double CursorX { get; }
        public double CursorY { get; }
        public bool Click { get; }
    }

    public enum RunEventType
    {
        FileSpawned,
        FileDamaged,
        FileDestroyed,
        FileInfected,
        TimeExtended,
        LevelUp,
        DogBit, // File은 강아지가 문 파일
        StaticArced // File은 전기가 튄 파일. 튄 순서대로 나온다
    }

    /// <summary>화면 연출용 기록. 시뮬레이션 결과에는 영향을 주지 않는다.</summary>
    public readonly struct RunEvent
    {
        public RunEvent(RunEventType type, RunFile file, double value, bool isCritical = false, bool isClick = false)
        {
            Type = type;
            File = file;
            Value = value;
            IsCritical = isCritical;
            IsClick = isClick;
        }

        public RunEventType Type { get; }
        public RunFile File { get; } // TimeExtended, LevelUp에서는 null
        public double Value { get; } // 피해량, 얻은 용량, 늘어난 초, 도달한 레벨
        public bool IsCritical { get; }
        public bool IsClick { get; } // 직접 클릭으로 준 피해인지
    }
}
