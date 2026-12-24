using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Game.Presentation
{
    /// <summary>부순 파일에서 튀어나와 용량 표시로 빨려 들어가는 조각. 정해진 개수만 만들어 오래된 것부터 다시 쓴다.</summary>
    public sealed class RewardChips
    {
        private const int ChipCount = 80;
        private const float ChipSize = 14;

        private sealed class Chip
        {
            public RectTransform Rect;
            public Vector2 From;
            public Vector2 Bend;
            public float Elapsed;
            public float Seconds;
            public double Value;
            public bool IsFlying;
        }

        private readonly List<Chip> _chips = new List<Chip>();
        private readonly Action _onArrive;
        private int _next;

        public RewardChips(Transform layer, Action onArrive)
        {
            _onArrive = onArrive;
            for (var i = 0; i < ChipCount; i++)
            {
                var image = RetroUi.Panel(layer, "Chip", "panel_raised", 0, 0, ChipSize, ChipSize);
                image.raycastTarget = false;
                image.color = new Color32(255, 215, 70, 255);
                image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                image.gameObject.SetActive(false);
                _chips.Add(new Chip { Rect = image.rectTransform });
            }
        }

        /// <summary>아직 도착하지 않은 용량. 표시할 숫자에서 뺀다.</summary>
        public double InFlight { get; private set; }

        public void Launch(Vector2 position, double reward, int count)
        {
            for (var i = 0; i < count; i++)
            {
                var chip = _chips[_next];
                _next = (_next + 1) % _chips.Count;
                if (chip.IsFlying) Land(chip);

                chip.From = position;
                chip.Bend = position + Random.insideUnitCircle.normalized * Random.Range(90f, 170f);
                chip.Elapsed = 0;
                chip.Seconds = Random.Range(0.45f, 0.7f);
                chip.Value = reward / count;
                chip.IsFlying = true;
                chip.Rect.anchoredPosition = position;
                chip.Rect.gameObject.SetActive(true);
                InFlight += chip.Value;
            }
        }

        public void Update(float deltaTime, Vector2 target)
        {
            foreach (var chip in _chips)
            {
                if (!chip.IsFlying) continue;

                chip.Elapsed += deltaTime;
                var time = chip.Elapsed / chip.Seconds;
                if (time >= 1)
                {
                    Land(chip);
                    _onArrive();
                    continue;
                }

                // 바깥으로 튀었다가 점점 빠르게 빨려 들어가는 곡선
                var t = Mathf.Pow(time, 1.8f);
                chip.Rect.anchoredPosition = Vector2.Lerp(Vector2.Lerp(chip.From, chip.Bend, t), Vector2.Lerp(chip.Bend, target, t), t);
                chip.Rect.localScale = Vector3.one * Mathf.Lerp(1, 0.6f, t);
            }
        }

        private void Land(Chip chip)
        {
            chip.IsFlying = false;
            chip.Rect.gameObject.SetActive(false);
            InFlight -= chip.Value;
        }
    }
}
