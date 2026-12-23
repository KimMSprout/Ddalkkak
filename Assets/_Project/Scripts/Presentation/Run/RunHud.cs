using System.Collections.Generic;
using System.Linq;
using Game.Domain;
using TMPro;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>위쪽의 시간·용량·경험치와 아래 작업 표시줄의 증강.</summary>
    public sealed class RunHud
    {
        private const double LowTimeSeconds = 10;

        private readonly TextMeshProUGUI _time;
        private readonly TextMeshProUGUI _reward;
        private readonly TextMeshProUGUI _level;
        private readonly ProgressBar _experience;
        private readonly Transform _taskbar;
        private readonly Dictionary<string, TextMeshProUGUI> _augments = new Dictionary<string, TextMeshProUGUI>();

        public RunHud(Transform stage, string folderName)
        {
            var bar = RetroUi.Panel(stage, "Hud", "panel_raised", 0, 0, RetroUi.StageWidth, 44);
            RetroUi.Label(bar.transform, folderName + " 폴더", 16, 14, 0, 150, 44);
            _level = RetroUi.Label(bar.transform, "", 16, 180, 0, 70, 44, TextAlignmentOptions.Right, true);
            _experience = new ProgressBar(bar.transform, 260, 10, 270, 24, RetroUi.TitleColor);
            var clock = RetroUi.Panel(bar.transform, "Time", "panel_sunken", 565, 4, 150, 36);
            _time = RetroUi.Label(clock.transform, "", 26, 0, 0, 150, 36, TextAlignmentOptions.Center, true);
            _reward = RetroUi.Label(bar.transform, "", 22, 960, 0, 304, 44, TextAlignmentOptions.Right, true);

            _taskbar = RetroUi.Panel(stage, "Taskbar", "panel_raised", 0, RetroUi.StageHeight - RetroUi.TaskbarHeight,
                RetroUi.StageWidth, RetroUi.TaskbarHeight).transform;
        }

        public void Refresh(RunSimulation run)
        {
            _time.text = run.RemainingSeconds.ToString("F1");
            _time.color = run.RemainingSeconds <= LowTimeSeconds ? RetroUi.AlertColor : RetroUi.TextColor;
            _reward.text = "+" + RetroUi.Megabytes(run.Reward);
            _level.text = "Lv." + run.Level;
            _experience.Set((double)run.Experience / run.RequiredExperience);
        }

        public void RefreshAugments(RunSimulation run, IReadOnlyList<AugmentData> all)
        {
            foreach (var pair in run.AugmentStacks)
            {
                if (!_augments.TryGetValue(pair.Key, out var label))
                {
                    var data = all.First(augment => augment.id == pair.Key);
                    var chip = RetroUi.Panel(_taskbar, data.id, "panel_pressed", 6 + _augments.Count * 126, 4, 122, 32);
                    RetroUi.Image(chip.transform, "Icon", "stat_" + data.stat, 5, 5, 22, 22);
                    RetroUi.Label(chip.transform, data.displayName, 12, 30, 0, 68, 32);
                    label = RetroUi.Label(chip.transform, "", 13, 96, 0, 22, 32, TextAlignmentOptions.Right, true);
                    _augments.Add(pair.Key, label);
                }

                label.text = pair.Value > 1 ? "×" + pair.Value : "";
            }
        }
    }
}
