using System;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Game.Presentation
{
    /// <summary>정산 창. 용량이 0부터 올라가고, 기록이 한 줄씩 나온 뒤, 최고 기록이면 도장이 찍힌다.</summary>
    public sealed class ResultWindow
    {
        private const float OpenDelay = 0.6f; // 판이 끝났다는 글자를 보여 준 뒤에 연다
        private const float OpenSeconds = 0.2f;
        private const float CountSeconds = 0.9f;
        private const float LineInterval = 0.15f;
        private const float StampSeconds = 0.14f;
        private const float ShakeSeconds = 0.2f;
        private const float DimAlpha = 0.4f;
        private const float FanfareDelay = 0.25f; // 도장 소리에 묻히지 않게 조금 뒤에 울린다
        private const int LineCount = 3;

        private readonly GameSounds _sounds;
        private readonly Image _dim;
        private readonly RectTransform _window;
        private readonly Vector2 _windowPosition;
        private readonly TextMeshProUGUI _reward;
        private readonly TextMeshProUGUI _records;
        private readonly RectTransform _stamp;
        private readonly TextMeshProUGUI _status;
        private readonly Button _button;
        private readonly long _amount;
        private readonly bool _isNewRecord;
        private float _elapsed;
        private long _shown;
        private bool _hasLanded;
        private bool _hasCheered;

        public ResultWindow(Transform stage, RunResult result, bool isNewRecord, GameSounds sounds, Action onContinue)
        {
            _sounds = sounds;
            _amount = result.Reward;
            _isNewRecord = isNewRecord;
            _dim = RetroUi.Image(stage, "Dim", null, 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);

            var content = RetroUi.Window(stage, "정리 완료", 420, 180, 440, 330);
            _window = (RectTransform)content.parent;
            RetroUi.CenterPivot(_window);
            _windowPosition = _window.anchoredPosition;

            RetroUi.Label(content, "확보한 용량", 16, 0, 12, 424, 24, TextAlignmentOptions.Center);
            _reward = RetroUi.Label(content, "", 40, 0, 38, 424, 54, TextAlignmentOptions.Center, true);
            RetroUi.CenterPivot(_reward.rectTransform);
            _records = RetroUi.Label(content, $"부순 파일  {result.DestroyedFiles}개\n도달 레벨  {result.Level}\n정리 시간  {result.Seconds:F0}초", 16,
                0, 118, 424, 78, TextAlignmentOptions.Center);
            _stamp = CreateStamp(content);
            _status = RetroUi.Label(content, "", 13, 0, 212, 424, 22, TextAlignmentOptions.Center);
            _button = RetroUi.Button(content, "", 112, 240, 200, 38, onContinue);
            RetroUi.Label(_button.transform, "강화하러 가기 [Space]", 16, 0, 0, 200, 38, TextAlignmentOptions.Center);
            ShowSaving();
            Animate(0);
        }

        /// <summary>창이 다 열렸는지. 연타하던 클릭이 결과를 보기도 전에 창을 넘기지 않게 한다.</summary>
        public bool IsReady => _elapsed >= OpenDelay + OpenSeconds + CountSeconds / 2;

        public void ShowSaving() => Show("저장하는 중...", RetroUi.MutedColor, false);
        public void ShowSaved() => Show("저장했습니다", RetroUi.MutedColor, true);
        public void ShowQueued() => ShowProblem("연결이 끊겼습니다. 다시 연결되면 자동으로 저장합니다.");
        public void ShowRejected() => ShowProblem("서버가 이 판의 결과를 받아들이지 않았습니다.");

        public void Animate(float deltaTime)
        {
            _elapsed += deltaTime;
            var time = _elapsed - OpenDelay;
            _dim.color = new Color(0, 0, 0, DimAlpha * Mathf.Clamp01(time / OpenSeconds));
            _window.localScale = Vector3.one * (time <= 0 ? 0 : Mathf.LerpUnclamped(0.6f, 1, RetroUi.EaseOutBack(time / OpenSeconds)));

            time -= OpenSeconds;
            var counted = 1 - Mathf.Pow(1 - Mathf.Clamp01(time / CountSeconds), 3); // 빠르게 오르다가 끝에서 느려진다
            var shown = counted >= 1 ? _amount : (long)(_amount * (double)counted);
            if (shown != _shown) _sounds.Play(Sound.Count, 0.8f + 0.6f * counted);
            _shown = shown;
            _reward.text = RetroUi.Megabytes(shown);

            time -= CountSeconds;
            _reward.rectTransform.localScale = Vector3.one * (1 + 0.25f * Pulse(time, 0.2f));
            var lines = time < 0 ? 0 : Mathf.Min(LineCount, 1 + (int)(time / LineInterval));
            if (lines > _records.maxVisibleLines) _sounds.Play(Sound.Key);
            _records.maxVisibleLines = lines;

            time -= LineInterval * LineCount;
            AnimateStamp(time);
        }

        /// <summary>크게 나타나 내려찍히고, 닿는 순간 창이 흔들린다.</summary>
        private void AnimateStamp(float time)
        {
            var isVisible = _isNewRecord && time >= 0;
            _stamp.gameObject.SetActive(isVisible);
            if (!isVisible) return;

            var fall = Mathf.Clamp01(time / StampSeconds);
            _stamp.localScale = Vector3.one * Mathf.Lerp(3, 1, fall * fall);
            if (fall >= 1 && !_hasLanded)
            {
                _hasLanded = true;
                _sounds.Play(Sound.Stamp);
            }

            if (time >= StampSeconds + FanfareDelay && !_hasCheered)
            {
                _hasCheered = true;
                _sounds.Play(Sound.NewRecord);
            }

            _window.anchoredPosition = _windowPosition + Random.insideUnitCircle.normalized * (8 * Pulse(time - StampSeconds, ShakeSeconds));
        }

        /// <summary>시작한 순간이 1이고 seconds 동안 0으로 줄어든다. 시작 전에는 0.</summary>
        private static float Pulse(float time, float seconds) => time < 0 ? 0 : Mathf.Clamp01(1 - time / seconds);

        private static RectTransform CreateStamp(Transform content)
        {
            var frame = RetroUi.Image(content, "Stamp", null, 292, 122, 124, 60);
            frame.color = RetroUi.AlertColor;
            var inside = RetroUi.Image(frame.transform, "Inside", null, 4, 4, 116, 52);
            inside.color = new Color32(255, 240, 225, 255);
            RetroUi.Label(inside.transform, "최고 기록\n갱신!", 18, 0, 0, 116, 52, TextAlignmentOptions.Center, true).color = RetroUi.AlertColor;

            RetroUi.CenterPivot(frame.rectTransform);
            frame.rectTransform.localRotation = Quaternion.Euler(0, 0, 12);
            return frame.rectTransform;
        }

        private void ShowProblem(string status)
        {
            _sounds.Play(Sound.Denied);
            Show(status, RetroUi.AlertColor, true);
        }

        private void Show(string status, Color color, bool enabled)
        {
            _status.text = status;
            _status.color = color;
            RetroUi.SetEnabled(_button, enabled);
        }
    }
}
