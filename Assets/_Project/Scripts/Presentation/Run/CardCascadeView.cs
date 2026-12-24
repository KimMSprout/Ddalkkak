using System;
using System.Collections.Generic;
using Game.Domain;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>튀어 다니는 카드와 화면에 찍히며 남는 잔상. 정해진 개수만 만들어 오래된 것부터 다시 쓴다.</summary>
    public sealed class CardCascadeView
    {
        private const float Width = 54;
        private const float Height = 78;
        private const int StampCount = 200; // 브라우저에서 느려지지 않게 잔상 수를 묶는다
        private const float StampInterval = 0.035f;
        private const float StampSeconds = 0.6f;
        private const float FadeSeconds = 0.3f;

        private static readonly string[] Faces = { "card_spade", "card_heart", "card_club", "card_diamond" };

        private sealed class Stamp
        {
            public Image Image;
            public float Remaining;
        }

        private readonly List<Stamp> _stamps = new List<Stamp>();
        private readonly Func<double, double, Vector2> _toBoard;
        private int _next;
        private float _sinceStamp;

        public CardCascadeView(Transform layer, Func<double, double, Vector2> toBoard)
        {
            _toBoard = toBoard;
            for (var i = 0; i < StampCount; i++)
            {
                var image = RetroUi.Image(layer, "Card", null, 0, 0, Width, Height);
                image.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                image.gameObject.SetActive(false);
                _stamps.Add(new Stamp { Image = image });
            }
        }

        public void Update(IReadOnlyList<RunCard> cards, float deltaTime)
        {
            foreach (var stamp in _stamps)
            {
                if (stamp.Remaining <= 0) continue;
                stamp.Remaining -= deltaTime;
                stamp.Image.gameObject.SetActive(stamp.Remaining > 0);
                stamp.Image.color = new Color(1, 1, 1, Mathf.Clamp01(stamp.Remaining / FadeSeconds));
            }

            _sinceStamp += deltaTime;
            if (_sinceStamp < StampInterval) return;

            _sinceStamp = 0;
            foreach (var card in cards)
            {
                var stamp = _stamps[_next];
                _next = (_next + 1) % _stamps.Count;
                stamp.Remaining = StampSeconds;
                stamp.Image.sprite = Art.Get(Faces[card.Id % Faces.Length]);
                stamp.Image.color = Color.white;
                stamp.Image.rectTransform.anchoredPosition = _toBoard(card.X, card.Y);
                stamp.Image.transform.SetAsLastSibling();
                stamp.Image.gameObject.SetActive(true);
            }
        }
    }
}
