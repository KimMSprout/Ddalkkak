using System;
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
        private const int CountdownSeconds = 5;
        private const float TickSeconds = 0.3f;
        private const float CountdownFadeSeconds = 0.9f;
        private const float RewardRight = RetroUi.StageWidth - 16;
        private const float BarMiddle = -22;
        private const float BumpSeconds = 0.15f;
        private const float LevelUpSeconds = 0.5f;
        private const float ChipSeconds = 0.35f;
        private const double WarningRatio = 0.8; // 블루 스크린이 곧 터진다고 알리는 오류 비율

        private static readonly Color RewardBumpColor = new Color32(190, 110, 0, 255);
        private static readonly Color LevelUpColor = new Color32(255, 235, 110, 255);

        private readonly GameSounds _sounds;
        private readonly MuteButton _mute;
        private readonly TextMeshProUGUI _time;
        private readonly TextMeshProUGUI _countdown;
        private readonly TextMeshProUGUI _reward;
        private readonly TextMeshProUGUI _level;
        private readonly ProgressBar _experience;
        private readonly Transform _taskbar;
        private readonly ProgressBar _errorGauge; // 블루 스크린을 찍지 않았으면 null
        private readonly TextMeshProUGUI _errorCount;
        private readonly Dictionary<string, TextMeshProUGUI> _augments = new Dictionary<string, TextMeshProUGUI>();
        private bool _isWarned;
        private int _lastSecond = int.MaxValue;
        private float _sinceTick = float.MaxValue;
        private double _shownReward;
        private float _bump;
        private float _shownExperience;
        private float _levelUp;
        private RectTransform _newChip;
        private float _chipBump;

        /// <param name="board">마지막 카운트다운을 파일 뒤에 크게 그릴 바탕화면.</param>
        public RunHud(Transform stage, RectTransform board, string folderName, bool hasBlueScreen, GameSounds sounds, Action onQuit)
        {
            _sounds = sounds;
            _countdown = RetroUi.Label(board, "", 300, 0, 0, board.sizeDelta.x, board.sizeDelta.y, TextAlignmentOptions.Center, true);
            _countdown.transform.SetAsFirstSibling();
            RetroUi.CenterPivot(_countdown.rectTransform);

            var bar = RetroUi.Panel(stage, "Hud", "panel_raised", 0, 0, RetroUi.StageWidth, 44);
            RetroUi.Label(bar.transform, folderName + " 폴더", 16, 14, 0, 150, 44);
            _level = RetroUi.Label(bar.transform, "", 16, 180, 0, 70, 44, TextAlignmentOptions.Right, true);
            _level.rectTransform.pivot = new Vector2(1, 0.5f); // 커질 때 경험치 바에 가려지지 않게 왼쪽으로 자란다
            _level.rectTransform.anchoredPosition = new Vector2(250, BarMiddle);
            _experience = new ProgressBar(bar.transform, 260, 10, 270, 24, RetroUi.TitleColor);
            var clock = RetroUi.Panel(bar.transform, "Time", "panel_sunken", 565, 4, 150, 36);
            _time = RetroUi.Label(clock.transform, "", 26, 0, 0, 150, 36, TextAlignmentOptions.Center, true);
            RetroUi.CenterPivot(_time.rectTransform);
            RetroUi.Button(bar.transform, "종료 [Esc]", 727, 6, 110, 32, onQuit);
            _mute = new MuteButton(bar.transform, 843, 6, sounds);
            _reward = RetroUi.Label(bar.transform, "", 22, 0, 0, 304, 44, TextAlignmentOptions.Right, true);
            _reward.rectTransform.pivot = new Vector2(1, 0.5f); // 커질 때 화면 밖으로 나가지 않게 오른쪽 끝을 고정한다
            _reward.rectTransform.anchoredPosition = new Vector2(RewardRight, BarMiddle);

            _taskbar = RetroUi.Panel(stage, "Taskbar", "panel_raised", 0, RetroUi.StageHeight - RetroUi.TaskbarHeight,
                RetroUi.StageWidth, RetroUi.TaskbarHeight).transform;
            if (!hasBlueScreen) return;

            _errorCount = RetroUi.Label(_taskbar, "", 13, 1050, 0, 86, RetroUi.TaskbarHeight, TextAlignmentOptions.Right, true);
            _errorGauge = new ProgressBar(_taskbar, 1144, 9, 126, 22, new Color32(0, 0, 200, 255));
        }

        /// <summary>용량 숫자의 가운데. 무대의 왼쪽 위에서 잰 위치다.</summary>
        public Vector2 RewardPosition => new Vector2(RewardRight - _reward.renderedWidth / 2, BarMiddle);

        public void BumpReward() => _bump = BumpSeconds;

        /// <summary>경험치 바가 가득 찬 채로 번쩍인다.</summary>
        public void ShowLevelUp() => _levelUp = LevelUpSeconds;

        /// <param name="reward">표시할 용량. 조각이 아직 날아오는 중이면 실제보다 작다.</param>
        public void Animate(RunSimulation run, double reward, float deltaTime)
        {
            _mute.Update();
            AnimateTime(deltaTime);
            AnimateReward(reward, deltaTime);
            AnimateExperience((float)run.Experience / run.RequiredExperience, deltaTime);

            if (_newChip == null) return;
            _chipBump = Mathf.Max(0, _chipBump - deltaTime);
            _newChip.localScale = Vector3.one * Mathf.LerpUnclamped(1.4f, 1, RetroUi.EaseOutBack(1 - _chipBump / ChipSeconds));
        }

        private void AnimateTime(float deltaTime)
        {
            _sinceTick += deltaTime;
            _time.rectTransform.localScale = Vector3.one * (1 + 0.22f * Mathf.Clamp01(1 - _sinceTick / TickSeconds));
            var remaining = Mathf.Clamp01(1 - _sinceTick / CountdownFadeSeconds);
            _countdown.color = new Color(1, 1, 1, 0.22f * remaining);
            _countdown.rectTransform.localScale = Vector3.one * (0.8f + 0.4f * remaining);
        }

        /// <summary>남은 시간이 10초 아래에서 1초 줄어들 때마다 시계가 뛴다.</summary>
        private void TickLastSeconds(double remainingSeconds)
        {
            var second = (int)System.Math.Ceiling(remainingSeconds);
            var isTick = second < _lastSecond && second > 0 && second <= LowTimeSeconds;
            _lastSecond = second;
            if (!isTick) return;

            _sinceTick = 0;
            var isCountdown = second <= CountdownSeconds;
            _sounds.Play(Sound.Tick, isCountdown ? 1.5f : 1, isCountdown ? 1 : 0.5f);
            _countdown.text = isCountdown ? second.ToString() : "";
        }

        private void AnimateExperience(float experience, float deltaTime)
        {
            _levelUp = Mathf.Max(0, _levelUp - deltaTime);
            var flash = _levelUp / LevelUpSeconds;
            _level.rectTransform.localScale = Vector3.one * (1 + 0.5f * flash);
            _level.color = Color.Lerp(RetroUi.TextColor, RewardBumpColor, flash);
            _experience.SetColor(Color.Lerp(RetroUi.TitleColor, LevelUpColor, flash * 4)); // 밝은 색을 유지하다가 끝에서 빠르게 돌아온다

            _shownExperience = _levelUp > 0 ? 1 : Mathf.Lerp(_shownExperience, experience, 1 - Mathf.Exp(-16 * deltaTime));
            _experience.Set(_shownExperience);
        }

        /// <summary>표시 숫자가 실제 용량을 따라 올라간다.</summary>
        private void AnimateReward(double reward, float deltaTime)
        {
            _shownReward += (reward - _shownReward) * (1 - Mathf.Exp(-14 * deltaTime));
            if (System.Math.Abs(reward - _shownReward) < 0.5) _shownReward = reward;
            _reward.text = "+" + RetroUi.Megabytes((long)System.Math.Round(_shownReward));

            _bump = Mathf.Max(0, _bump - deltaTime);
            _reward.rectTransform.localScale = Vector3.one * (1 + 0.25f * _bump / BumpSeconds);
            _reward.color = Color.Lerp(RetroUi.TextColor, RewardBumpColor, _bump / BumpSeconds);
        }

        public void Refresh(RunSimulation run)
        {
            _time.text = run.RemainingSeconds.ToString("F1");
            _time.color = run.RemainingSeconds <= LowTimeSeconds ? RetroUi.AlertColor : RetroUi.TextColor;
            TickLastSeconds(run.RemainingSeconds);
            _level.text = "Lv." + run.Level;
            if (_errorGauge == null) return;

            _errorGauge.Set(Mathf.Clamp01((float)run.BlueScreenCharge / run.BlueScreenRequired));
            _errorCount.text = $"오류 {run.BlueScreenCharge}/{run.BlueScreenRequired}";
            var isWarned = run.BlueScreenCharge >= run.BlueScreenRequired * WarningRatio;
            if (isWarned && !_isWarned) _sounds.Play(Sound.Warning);
            _isWarned = isWarned;
            _errorCount.color = isWarned ? RetroUi.AlertColor : RetroUi.TextColor;
        }

        /// <param name="chosenId">방금 고른 증강. 작업 표시줄에서 튀어 오른다.</param>
        public void RefreshAugments(RunSimulation run, IReadOnlyList<AugmentData> all, string chosenId)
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
                    RetroUi.CenterPivot(chip.rectTransform);
                    _augments.Add(pair.Key, label);
                }

                label.text = pair.Value > 1 ? "×" + pair.Value : "";
            }

            if (_newChip != null) _newChip.localScale = Vector3.one;
            _newChip = (RectTransform)_augments[chosenId].transform.parent;
            _newChip.SetAsLastSibling();
            _chipBump = ChipSeconds;
        }
    }
}
