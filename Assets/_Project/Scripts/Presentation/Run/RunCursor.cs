using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>커서와 피해 범위 원. 클릭하면 커서가 눌리고 원이 번쩍이며 물결이 범위 끝까지 퍼진다.</summary>
    public sealed class RunCursor
    {
        private const float ClickSeconds = 0.18f;
        private const float CursorSize = 40;
        private const float IdleAlpha = 0.6f;

        private readonly RectTransform _cursor;
        private readonly Image _area;
        private readonly Image _wave;
        private Vector2 _wavePosition;
        private float _click;

        /// <param name="areaLayer">범위 원을 둘 곳. 피해 숫자를 가리지 않게 숫자보다 아래에 둔다.</param>
        public RunCursor(Transform areaLayer, Transform cursorLayer)
        {
            _area = Create(areaLayer, "radius", new Vector2(0.5f, 0.5f), 0);
            _area.color = new Color(1, 1, 1, IdleAlpha);
            _wave = Create(areaLayer, "radius", new Vector2(0.5f, 0.5f), 0);
            _wave.gameObject.SetActive(false);
            _cursor = CreatePointer(cursorLayer, CursorSize);
        }

        /// <summary>보조 커서에도 쓰는 화살표. 위치는 화살표 끝이다.</summary>
        public static RectTransform CreatePointer(Transform layer, float size) =>
            Create(layer, "cursor", new Vector2(0.06f, 0.94f), size).rectTransform;

        public void Click(Vector2 position)
        {
            _click = ClickSeconds;
            _wavePosition = position;
            _wave.gameObject.SetActive(true);
        }

        /// <param name="diameter">피해 범위의 지름. 판정과 같은 크기여야 한다.</param>
        public void Render(Vector2 position, float diameter)
        {
            _cursor.anchoredPosition = position;
            _area.rectTransform.anchoredPosition = position;
            _area.rectTransform.sizeDelta = Vector2.one * diameter;
            _wave.rectTransform.anchoredPosition = _wavePosition;

            var remaining = _click / ClickSeconds;
            _wave.rectTransform.sizeDelta = Vector2.one * (diameter * Mathf.Lerp(0.3f, 1, 1 - remaining * remaining));
            _wave.color = new Color(1, 1, 1, remaining);
        }

        public void Animate(float deltaTime)
        {
            if (_click <= 0) return;

            _click = Mathf.Max(0, _click - deltaTime);
            var remaining = _click / ClickSeconds;
            _cursor.localScale = Vector3.one * (1 - 0.25f * remaining);
            _area.color = new Color(1, 1, 1, Mathf.Lerp(IdleAlpha, 1, remaining));
            if (_click <= 0) _wave.gameObject.SetActive(false);
        }

        private static Image Create(Transform layer, string sprite, Vector2 pivot, float size)
        {
            var image = RetroUi.Image(layer, sprite, sprite, 0, 0, size, size);
            image.rectTransform.pivot = pivot;
            return image;
        }
    }
}
