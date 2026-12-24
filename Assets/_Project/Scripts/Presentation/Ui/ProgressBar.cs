using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    public sealed class ProgressBar
    {
        private const float Padding = 4;

        private readonly Image _image;
        private readonly RectTransform _fill;
        private readonly float _maxWidth;

        public ProgressBar(Transform parent, float x, float y, float width, float height, Color color)
        {
            var frame = RetroUi.Panel(parent, "ProgressBar", "panel_sunken", x, y, width, height);
            frame.raycastTarget = false;
            _maxWidth = width - Padding * 2;
            Image fill = RetroUi.Image(frame.transform, "Fill", null, Padding, Padding, 0, height - Padding * 2);
            fill.color = color;
            _image = fill;
            _fill = fill.rectTransform;
        }

        public void SetColor(Color color) => _image.color = color;

        public void Set(double ratio) =>
            _fill.sizeDelta = new Vector2(_maxWidth * Mathf.Clamp01((float)ratio), _fill.sizeDelta.y);
    }
}
