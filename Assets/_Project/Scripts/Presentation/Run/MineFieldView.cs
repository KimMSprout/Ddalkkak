using System;
using System.Collections.Generic;
using Game.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>파일 자리에 남아 깜빡이는 지뢰와 폭발 고리.</summary>
    public sealed class MineFieldView
    {
        private const float MineSize = 48;
        private const float RingSeconds = 0.3f;
        private const int RingCount = 8;

        private static readonly Color FireColor = new Color32(255, 150, 40, 255);
        // 지뢰 찾기의 숫자 색. 청록 바탕에서 보이게 밝게 했다
        private static readonly Color[] NumberColors =
        {
            new Color32(120, 170, 255, 255), new Color32(130, 255, 130, 255), new Color32(255, 110, 100, 255),
            new Color32(190, 150, 255, 255), new Color32(255, 190, 90, 255)
        };

        private sealed class Ring
        {
            public Image Image;
            public float Remaining;
            public float Radius;
        }

        private readonly RectTransform _layer;
        private readonly RunEffects _effects;
        private readonly Func<double, double, Vector2> _toBoard;
        private readonly List<Image> _mines = new List<Image>();
        private readonly List<Ring> _rings = new List<Ring>();
        private int _nextRing;

        public MineFieldView(RectTransform layer, RunEffects effects, Func<double, double, Vector2> toBoard)
        {
            _layer = layer;
            _effects = effects;
            _toBoard = toBoard;
            for (var i = 0; i < RingCount; i++)
            {
                var image = RetroUi.Image(layer, "Blast", "radius", 0, 0, 0, 0);
                image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                image.gameObject.SetActive(false);
                _rings.Add(new Ring { Image = image });
            }
        }

        public void Explode(Vector2 position, float radius, int hits)
        {
            var ring = _rings[_nextRing];
            _nextRing = (_nextRing + 1) % _rings.Count;
            ring.Remaining = RingSeconds;
            ring.Radius = radius;
            ring.Image.rectTransform.anchoredPosition = position;
            ring.Image.gameObject.SetActive(true);
            _effects.Burst(position, 14, FireColor);
            _effects.Strike(position, 24, FireColor);
            if (hits > 0) _effects.ShowText(hits.ToString(), position, 44, NumberColors[Mathf.Min(hits, NumberColors.Length) - 1], 2.4f);
        }

        public void Update(IReadOnlyList<RunMine> mines, float deltaTime)
        {
            while (_mines.Count < mines.Count)
            {
                var image = RetroUi.Image(_layer, "Mine", "mine", 0, 0, MineSize, MineSize);
                image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _mines.Add(image);
            }

            for (var i = 0; i < _mines.Count; i++)
            {
                _mines[i].gameObject.SetActive(i < mines.Count);
                if (i >= mines.Count) continue;

                var fuse = (float)mines[i].Fuse;
                _mines[i].rectTransform.anchoredPosition = _toBoard(mines[i].X, mines[i].Y);
                _mines[i].rectTransform.localScale = Vector3.one * (1.25f - 0.4f * fuse + 0.1f * Mathf.Sin(fuse * 40)); // 터지기 직전까지 부푼다
                _mines[i].color = Color.Lerp(new Color32(255, 120, 100, 255), Color.white, fuse * 2);
            }

            foreach (var ring in _rings)
            {
                if (ring.Remaining <= 0) continue;
                ring.Remaining -= deltaTime;
                ring.Image.gameObject.SetActive(ring.Remaining > 0);
                var remaining = Mathf.Clamp01(ring.Remaining / RingSeconds);
                ring.Image.rectTransform.sizeDelta = Vector2.one * (ring.Radius * 2 * (1 - remaining * remaining));
                ring.Image.color = new Color(1, 0.75f, 0.35f, remaining);
            }
        }
    }
}
