using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>떠오르는 숫자, 부서진 파일의 조각, 작은 불꽃. 정해진 개수만 만들어 오래된 것부터 다시 쓴다.</summary>
    public sealed class RunEffects
    {
        private const int TextCount = 60;
        private const int BitCount = 160;
        private const int ShardCount = 240;
        private const float TextSeconds = 0.7f;
        private const float ShardSeconds = 0.6f;
        private const float StrikeSeconds = 0.2f;
        private const int StrikeCount = 80;
        private const float BitSeconds = 0.5f;
        private const float Gravity = 900;
        private const float TextSpeed = 120;
        private const float TextGravity = 140; // 빠르게 솟았다가 느려진다
        private const float PopSeconds = 0.12f;

        private static readonly Color WindowColor = new Color32(192, 192, 192, 255);

        private sealed class Particle
        {
            public RectTransform Rect;
            public Graphic Graphic;
            public Vector2 Velocity;
            public float Remaining;
            public float Spin; // 초당 회전 각도
            public float Pop; // 나타날 때의 크기 배율. 곧 1로 줄어든다
        }

        private readonly List<Particle> _texts = new List<Particle>();
        private readonly List<Particle> _bits = new List<Particle>();
        private readonly List<Particle> _shards = new List<Particle>();
        private readonly List<Particle> _strikes = new List<Particle>();
        private int _nextText;
        private int _nextBit;
        private int _nextShard;
        private int _nextStrike;

        public RunEffects(Transform layer)
        {
            for (var i = 0; i < ShardCount; i++)
            {
                var shard = RetroUi.Rect(layer, "Shard", 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
                shard.raycastTarget = false;
                shard.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _shards.Add(Create(shard));
            }

            for (var i = 0; i < StrikeCount; i++)
            {
                var line = RetroUi.Image(layer, "Strike", null, 0, 0, 30, 5);
                line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                _strikes.Add(Create(line));
            }

            for (var i = 0; i < BitCount; i++)
            {
                var bit = RetroUi.Image(layer, "Bit", null, 0, 0, 7, 7);
                _bits.Add(Create(bit));
            }

            for (var i = 0; i < TextCount; i++)
            {
                var label = RetroUi.Label(layer, "", 16, 0, 0, 200, 30, TextAlignmentOptions.Center, true);
                label.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                label.fontSharedMaterial = Art.BoldOutline;
                label.textWrappingMode = TextWrappingModes.NoWrap;
                _texts.Add(Create(label));
            }
        }

        /// <param name="pop">나타나는 순간의 크기 배율.</param>
        public void ShowText(string text, Vector2 position, float size, Color color, float pop = 1.4f)
        {
            var particle = _texts[_nextText];
            _nextText = (_nextText + 1) % _texts.Count;
            particle.Rect.SetAsLastSibling();
            particle.Pop = pop;
            particle.Rect.localScale = Vector3.one * pop;
            var label = (TextMeshProUGUI)particle.Graphic;
            label.text = text;
            label.fontSize = size;
            Start(particle, position + new Vector2(Random.Range(-10f, 10f), Random.Range(-3f, 3f)), new Vector2(0, TextSpeed), TextSeconds, color);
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

        /// <summary>치명타의 충격선. 파일 둘레에서 사방으로 뻗는다.</summary>
        public void Strike(Vector2 position, float radius, Color color)
        {
            const int count = 8;
            var start = Random.Range(0f, 360f);
            for (var i = 0; i < count; i++)
            {
                var particle = _strikes[_nextStrike];
                _nextStrike = (_nextStrike + 1) % _strikes.Count;
                var rotation = Quaternion.Euler(0, 0, start + i * 360f / count);
                Vector2 direction = rotation * Vector3.right;
                particle.Rect.localRotation = rotation;
                particle.Rect.localScale = Vector3.one;
                Start(particle, position + direction * radius, direction * 320, StrikeSeconds, i % 2 == 0 ? Color.white : color);
            }
        }

        /// <summary>아이콘 그림을 잘라 만든 조각이 바깥으로 튄다. 조각 색은 파일 그림을 그대로 따른다.</summary>
        public void ShatterIcon(Sprite sprite, Vector2 center, Vector2 size, Color tint)
        {
            const int count = 4;
            var texture = sprite.texture;
            var area = sprite.textureRect;
            var cell = new Vector2(area.width / texture.width, area.height / texture.height) / count;
            var origin = new Vector2(area.x / texture.width, area.y / texture.height);
            for (var row = 0; row < count; row++)
            for (var column = 0; column < count; column++)
            {
                var uv = new Rect(origin + Vector2.Scale(cell, new Vector2(column, row)), cell);
                AddShard(texture, uv, center, size, column, row, count, count, tint);
            }
        }

        /// <summary>광고 창이 제목 표시줄과 회색 바탕 조각으로 부서진다.</summary>
        public void ShatterWindow(Vector2 center, Vector2 size, Color tint)
        {
            const int columns = 8;
            const int rows = 5;
            for (var row = 0; row < rows; row++)
            for (var column = 0; column < columns; column++)
            {
                var color = row == rows - 1 ? RetroUi.TitleColor : WindowColor;
                AddShard(null, new Rect(0, 0, 1, 1), center, size, column, row, columns, rows, color * tint);
            }
        }

        public void Update(float deltaTime)
        {
            foreach (var text in _texts)
            {
                Animate(text, deltaTime, TextGravity);
                var popped = Mathf.Clamp01((TextSeconds - text.Remaining) / PopSeconds);
                text.Rect.localScale = Vector3.one * Mathf.Lerp(text.Pop, 1, popped);
            }

            foreach (var bit in _bits) Animate(bit, deltaTime, Gravity);
            foreach (var line in _strikes)
            {
                Animate(line, deltaTime, 0);
                line.Rect.localScale = new Vector3(1, Mathf.Clamp01(line.Remaining / StrikeSeconds), 1); // 가늘어지며 사라진다
            }

            foreach (var shard in _shards)
            {
                Animate(shard, deltaTime, Gravity);
                shard.Rect.localScale = Vector3.one * Mathf.Lerp(0.3f, 1, shard.Remaining / ShardSeconds); // 뒤의 파일을 오래 가리지 않게 작아진다
                shard.Rect.localRotation *= Quaternion.Euler(0, 0, shard.Spin * deltaTime);
            }
        }

        /// <param name="row">아래에서부터 센 줄.</param>
        private void AddShard(Texture texture, Rect uv, Vector2 center, Vector2 size, int column, int row, int columns, int rows, Color color)
        {
            var particle = _shards[_nextShard];
            _nextShard = (_nextShard + 1) % _shards.Count;
            var image = (RawImage)particle.Graphic;
            image.texture = texture;
            image.uvRect = uv;
            particle.Rect.sizeDelta = new Vector2(size.x / columns, size.y / rows);
            particle.Rect.localRotation = Quaternion.identity;
            particle.Rect.localScale = Vector3.one;
            particle.Spin = Random.Range(-540f, 540f);

            // 가운데에서 먼 조각일수록 빠르게 튄다
            var outward = new Vector2((column + 0.5f) / columns - 0.5f, (row + 0.5f) / rows - 0.5f);
            var velocity = outward * Random.Range(450f, 850f) + new Vector2(Random.Range(-60f, 60f), Random.Range(120f, 260f));
            Start(particle, center + Vector2.Scale(outward, size), velocity, ShardSeconds, color);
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
