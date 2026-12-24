using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>프로그램을 설치하는 동안 뜨는 진행 창. 서버의 답이 늦으면 거의 찬 채로 기다린다.</summary>
    public sealed class InstallWindow
    {
        public const float FillSeconds = 1.2f;
        private const float OpenSeconds = 0.15f;
        private const float WaitingRatio = 0.97f;

        private static readonly string[] Steps = { "파일을 복사하는 중...", "레지스트리를 고치는 중...", "바로 가기를 만드는 중..." };

        private readonly Image _dim;
        private readonly RectTransform _window;
        private readonly TextMeshProUGUI _name;
        private readonly TextMeshProUGUI _step;
        private readonly ProgressBar _bar;
        private float _elapsed;

        public InstallWindow(Transform stage)
        {
            _dim = RetroUi.Image(stage, "Dim", null, -320, -240, RetroUi.StageWidth + 640, RetroUi.StageHeight + 480);
            _dim.color = new Color(0, 0, 0, 0.4f);
            _dim.raycastTarget = true; // 설치하는 동안 다른 것을 누르지 못하게 한다
            var content = RetroUi.Window(stage, "설치 마법사", 430, 260, 420, 190);
            _window = (RectTransform)content.parent;
            RetroUi.CenterPivot(_window);
            _name = RetroUi.Label(content, "", 20, 0, 12, 404, 32, TextAlignmentOptions.Center, true);
            _bar = new ProgressBar(content, 32, 58, 340, 30, RetroUi.TitleColor);
            _step = RetroUi.Label(content, "", 14, 0, 100, 404, 24, TextAlignmentOptions.Center);
            SetVisible(false);
        }

        public void Show(string programName)
        {
            _name.text = programName;
            _elapsed = 0;
            SetVisible(true);
            Animate(0);
        }

        public void Hide() => SetVisible(false);

        public void Animate(float deltaTime)
        {
            if (!_window.gameObject.activeSelf) return;

            _elapsed += deltaTime;
            _window.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1, RetroUi.EaseOutBack(_elapsed / OpenSeconds));
            // 옛날 설치 화면처럼 한 칸씩 뚝뚝 찬다
            var ratio = Mathf.Floor(Mathf.Clamp01(_elapsed / FillSeconds) * 12) / 12;
            _bar.Set(Mathf.Min(ratio, WaitingRatio));
            _step.text = Steps[Mathf.Min((int)(ratio * Steps.Length), Steps.Length - 1)];
        }

        private void SetVisible(bool visible)
        {
            _dim.gameObject.SetActive(visible);
            _window.gameObject.SetActive(visible);
        }
    }
}
