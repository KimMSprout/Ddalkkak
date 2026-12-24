using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>화면을 통째로 덮는 파란 오류 화면. 잠깐 멈춘 뒤 조각나며 떨어진다.</summary>
    public sealed class BlueScreenView
    {
        public const float HoldSeconds = 0.6f;

        // 화면 비율이 16:9가 아니면 무대 바깥에 여백이 생긴다. 그곳까지 덮도록 사방으로 한 칸씩 더 깐다
        private const int Columns = 10 + 2;
        private const int Rows = 6 + 2;
        private const float BreakSeconds = 0.6f;
        private const float Gravity = 1900;

        private static readonly Color ScreenColor = new Color32(0, 0, 170, 255);

        private sealed class Tile
        {
            public Image Image;
            public Vector2 Home;
            public Vector2 Velocity;
            public float Spin;
        }

        private readonly RectTransform _root;
        private readonly GameObject _message;
        private readonly TextMeshProUGUI _files;
        private readonly TextMeshProUGUI _percent;
        private readonly List<Tile> _tiles = new List<Tile>();
        private float _elapsed;

        public BlueScreenView(Transform stage)
        {
            _root = RetroUi.Rect(stage, "BlueScreen", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            const float width = RetroUi.StageWidth / (Columns - 2);
            const float height = RetroUi.StageHeight / (Rows - 2);
            for (var row = 0; row < Rows; row++)
            for (var column = 0; column < Columns; column++)
            {
                var image = RetroUi.Image(_root, "Tile", null, (column - 1) * width, (row - 1) * height, width + 1, height + 1); // 틈이 보이지 않게 1픽셀 겹친다
                RetroUi.CenterPivot(image.rectTransform);
                _tiles.Add(new Tile { Image = image, Home = image.rectTransform.anchoredPosition });
            }

            var message = RetroUi.Rect(_root, "Message", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            _message = message.gameObject;
            var title = RetroUi.Image(message, "Title", null, 540, 190, 200, 38);
            title.color = new Color32(192, 192, 192, 255);
            RetroUi.Label(title.transform, "치명적 오류", 26, 0, 0, 200, 38, TextAlignmentOptions.Center, true).color = ScreenColor;
            _files = AddLine(message, 40, 262, 60);
            AddLine(message, 22, 340, 40).text = "* 모든 파일을 강제로 종료합니다.";
            _percent = AddLine(message, 22, 380, 40);
            AddLine(message, 22, 460, 40).text = "계속하려면 아무 파일이나 부수십시오 _";
            _root.gameObject.SetActive(false);
        }

        public void Show(int files)
        {
            _elapsed = 0;
            _files.text = $"파일 {files}개가 응답하지 않습니다";
            _message.SetActive(true);
            _root.gameObject.SetActive(true);
            foreach (var tile in _tiles)
            {
                tile.Image.color = ScreenColor;
                tile.Image.rectTransform.anchoredPosition = tile.Home;
                tile.Image.rectTransform.localRotation = Quaternion.identity;
                tile.Image.rectTransform.localScale = Vector3.one;
                var outward = tile.Home - new Vector2(RetroUi.StageWidth, -RetroUi.StageHeight) / 2;
                tile.Velocity = outward * Random.Range(0.8f, 2f) + new Vector2(Random.Range(-120f, 120f), Random.Range(100f, 520f));
                tile.Spin = Random.Range(-360f, 360f);
            }
        }

        public void Update(float deltaTime)
        {
            if (!_root.gameObject.activeSelf) return;

            _elapsed += deltaTime;
            _percent.text = $"* 메모리 비우는 중... {Mathf.Clamp01(_elapsed / (HoldSeconds * 0.85f)) * 100:0}%";
            var broken = _elapsed - HoldSeconds;
            if (broken < 0) return;

            _message.SetActive(false);
            if (broken >= BreakSeconds)
            {
                _root.gameObject.SetActive(false);
                return;
            }

            var remaining = 1 - broken / BreakSeconds;
            foreach (var tile in _tiles)
            {
                tile.Velocity += Vector2.down * (Gravity * deltaTime);
                tile.Image.rectTransform.anchoredPosition += tile.Velocity * deltaTime;
                tile.Image.rectTransform.localRotation *= Quaternion.Euler(0, 0, tile.Spin * deltaTime);
                tile.Image.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.5f, 1, remaining);
                tile.Image.color = new Color(ScreenColor.r, ScreenColor.g, ScreenColor.b, remaining); // 뒤에서 터지는 파일이 비쳐 보인다
            }
        }

        private static TextMeshProUGUI AddLine(Transform parent, float size, float y, float height)
        {
            var label = RetroUi.Label(parent, "", size, 0, y, RetroUi.StageWidth, height, TextAlignmentOptions.Center, true);
            label.color = Color.white;
            return label;
        }
    }
}
