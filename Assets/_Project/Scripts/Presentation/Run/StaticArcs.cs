using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>파일 사이로 꺾이며 튀는 전기. 정해진 개수만 만들어 오래된 것부터 다시 쓴다.</summary>
    public sealed class StaticArcs
    {
        private const int BoltCount = 60;
        private const int BoltsPerArc = 6;
        private const float BoltSeconds = 0.22f;
        private const float BoltThickness = 7;

        private static readonly Color BoltColor = new Color32(120, 230, 255, 255);

        private sealed class Bolt
        {
            public Image Image;
            public float Remaining;
        }

        private readonly List<Bolt> _bolts = new List<Bolt>();
        private int _nextBolt;

        public StaticArcs(Transform layer)
        {
            for (var i = 0; i < BoltCount; i++)
            {
                var image = RetroUi.Image(layer, "Bolt", null, 0, 0, 0, 0);
                image.rectTransform.pivot = new Vector2(0, 0.5f);
                image.gameObject.SetActive(false);
                _bolts.Add(new Bolt { Image = image });
            }
        }

        public void Show(Vector2 from, Vector2 to)
        {
            var side = Vector2.Perpendicular(to - from).normalized;
            var start = from;
            for (var i = 1; i <= BoltsPerArc; i++)
            {
                var end = Vector2.Lerp(from, to, (float)i / BoltsPerArc);
                if (i < BoltsPerArc) end += side * (Random.Range(10f, 22f) * (i % 2 == 0 ? 1 : -1));
                AddBolt(start, end, i % 2 == 0 ? Color.white : BoltColor);
                start = end;
            }
        }

        public void Update(float deltaTime)
        {
            foreach (var bolt in _bolts)
            {
                if (bolt.Remaining <= 0) continue;
                bolt.Remaining -= deltaTime;
                bolt.Image.gameObject.SetActive(bolt.Remaining > 0);
                var rect = bolt.Image.rectTransform;
                rect.sizeDelta = new Vector2(rect.sizeDelta.x, BoltThickness * Mathf.Clamp01(bolt.Remaining / BoltSeconds)); // 가늘어지며 사라진다
            }
        }

        private void AddBolt(Vector2 from, Vector2 to, Color color)
        {
            var bolt = _bolts[_nextBolt];
            _nextBolt = (_nextBolt + 1) % _bolts.Count;
            var line = to - from;
            var rect = bolt.Image.rectTransform;
            rect.anchoredPosition = from;
            rect.sizeDelta = new Vector2(line.magnitude + 3, BoltThickness);
            rect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(line.y, line.x) * Mathf.Rad2Deg);
            bolt.Image.color = color;
            bolt.Image.gameObject.SetActive(true);
            bolt.Remaining = BoltSeconds;
        }
    }
}
