using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>떠오르는 숫자와 부서진 조각. 정해진 개수만 만들어 오래된 것부터 다시 쓴다.</summary>
    public sealed class RunEffects
    {
        private const int TextCount = 60;
        private const int BitCount = 160;
        private const float TextSeconds = 0.7f;
        private const float BitSeconds = 0.5f;
        private const float Gravity = 900;

        private sealed class Particle
        {
            public RectTransform Rect;
            public Graphic Graphic;
            public Vector2 Velocity;
            public float Remaining;
        }

        private readonly List<Particle> _texts = new List<Particle>();
        private readonly List<Particle> _bits = new List<Particle>();
        private int _nextText;
        private int _nextBit;

        public RunEffects(Transform layer)
        {
            for (var i = 0; i < BitCount; i++)
            {
                var bit = RetroUi.Image(layer, "Bit", null, 0, 0, 7, 7);
                _bits.Add(Create(bit));
            }

            for (var i = 0; i < TextCount; i++)
            {
                var label = RetroUi.Label(layer, "", 16, 0, 0, 200, 30, TextAlignmentOptions.Center, true);
                label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _texts.Add(Create(label));
            }
        }

        public void ShowText(string text, Vector2 position, float size, Color color)
        {
            var particle = _texts[_nextText];
            _nextText = (_nextText + 1) % _texts.Count;
            var label = (TextMeshProUGUI)particle.Graphic;
            label.text = text;
            label.fontSize = size;
            Start(particle, position + Random.insideUnitCircle * 12, new Vector2(0, 60), TextSeconds, color);
        }

        public void Burst(Vector2 position, int count, Color color)
        {
            for (var i = 0; i < count; i++)
            {
                var particle = _bits[_nextBit];
                _nextBit = (_nextBit + 1) % _bits.Count;
                var velocity = new Vector2(Random.Range(-260f, 260f), Random.Range(80f, 380f));
                Start(particle, position, velocity, BitSeconds, Random.value < 0.4f ? Color.white : color);
            }
        }

        public void Update(float deltaTime)
        {
            foreach (var text in _texts) Animate(text, deltaTime, 0);
            foreach (var bit in _bits) Animate(bit, deltaTime, Gravity);
        }

        private static Particle Create(Graphic graphic)
        {
            graphic.gameObject.SetActive(false);
            return new Particle { Rect = graphic.rectTransform, Graphic = graphic };
        }

        private static void Start(Particle particle, Vector2 position, Vector2 velocity, float seconds, Color color)
        {
            particle.Rect.anchoredPosition = position;
            particle.Velocity = velocity;
            particle.Remaining = seconds;
            particle.Graphic.color = color;
            particle.Graphic.gameObject.SetActive(true);
        }

        private static void Animate(Particle particle, float deltaTime, float gravity)
        {
            if (particle.Remaining <= 0) return;

            particle.Remaining -= deltaTime;
            if (particle.Remaining <= 0)
            {
                particle.Graphic.gameObject.SetActive(false);
                return;
            }

            particle.Velocity += Vector2.down * (gravity * deltaTime);
            particle.Rect.anchoredPosition += particle.Velocity * deltaTime;
            var color = particle.Graphic.color;
            color.a = Mathf.Clamp01(particle.Remaining / 0.25f);
            particle.Graphic.color = color;
        }
    }
}
