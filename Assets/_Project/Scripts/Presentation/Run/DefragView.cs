using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>색색의 블록을 쏟으며 화면을 훑는 조각 모음 막대.</summary>
    public sealed class DefragView
    {
        private const float BlockSize = 26;
        private const float HeadWidth = 12;
        private const float TrailSeconds = 0.45f;
        private const int BlockCount = 200;

        private static readonly Color[] Colors =
        {
            new Color32(60, 110, 255, 255), new Color32(0, 220, 220, 255), new Color32(255, 255, 255, 255),
            new Color32(235, 60, 60, 255), new Color32(255, 220, 70, 255)
        };

        private sealed class Block
        {
            public Image Image;
            public Color Color;
            public float Remaining;
        }

        private readonly List<Block> _blocks = new List<Block>();
        private readonly Image _head;
        private readonly TextMeshProUGUI _label;
        private readonly float _boardWidth;
        private readonly int _rows;
        private int _next;
        private int _lastColumn = -1;

        public DefragView(RectTransform layer, float height)
        {
            _boardWidth = layer.sizeDelta.x;
            _rows = Mathf.RoundToInt(height / BlockSize);
            for (var i = 0; i < BlockCount; i++)
            {
                var image = RetroUi.Image(layer, "Block", null, 0, 0, BlockSize - 3, BlockSize - 3);
                image.gameObject.SetActive(false);
                _blocks.Add(new Block { Image = image });
            }

            _head = RetroUi.Image(layer, "Head", null, 0, 0, HeadWidth, height);
            _head.rectTransform.pivot = new Vector2(1, 0.5f);
            _label = RetroUi.Label(_head.transform, "", 18, -240, -26, 252, 24, TextAlignmentOptions.Right, true);
            _label.fontSharedMaterial = Art.BoldOutline;
            _label.color = Color.white;
            _head.gameObject.SetActive(false);
        }

        /// <param name="position">막대의 앞쪽 끝. 세로는 띠의 가운데다.</param>
        public void Update(bool isActive, Vector2 position, float deltaTime)
        {
            foreach (var block in _blocks)
            {
                if (block.Remaining <= 0) continue;
                block.Remaining -= deltaTime;
                block.Image.gameObject.SetActive(block.Remaining > 0);
                var color = block.Color;
                color.a = 0.9f * Mathf.Clamp01(block.Remaining / TrailSeconds);
                block.Image.color = color;
            }

            _head.gameObject.SetActive(isActive);
            if (!isActive)
            {
                _lastColumn = -1;
                return;
            }

            _head.rectTransform.anchoredPosition = position;
            _label.text = $"조각 모음 중... {Mathf.Clamp01(position.x / _boardWidth) * 100:0}%";
            var column = Mathf.Min((int)(position.x / BlockSize), (int)(_boardWidth / BlockSize) - 1);
            while (_lastColumn < column) AddColumn(++_lastColumn, position.y + _rows * BlockSize / 2);
        }

        private void AddColumn(int column, float top)
        {
            for (var row = 0; row < _rows; row++)
            {
                var block = _blocks[_next];
                _next = (_next + 1) % _blocks.Count;
                block.Color = Colors[Random.Range(0, Colors.Length)];
                block.Remaining = TrailSeconds * Random.Range(0.6f, 1f);
                block.Image.rectTransform.anchoredPosition = new Vector2(column * BlockSize, top - row * BlockSize);
                block.Image.gameObject.SetActive(true);
            }
        }
    }
}
