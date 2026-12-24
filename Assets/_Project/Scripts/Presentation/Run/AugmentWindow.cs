using System;
using System.Collections.Generic;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    public sealed class AugmentWindow
    {
        private const float CardWidth = 226;
        private const float WindowSeconds = 0.2f;
        private const float FirstCardDelay = 0.1f;
        private const float CardInterval = 0.07f;
        private const float CardSeconds = 0.22f;
        private const float DimAlpha = 0.4f;

        private readonly Image _dim;
        private readonly RectTransform _window;
        private readonly RectTransform _content;
        private readonly Action<int> _choose;
        private readonly List<RectTransform> _cards = new List<RectTransform>();
        private float _elapsed;

        public AugmentWindow(Transform stage, Action<int> choose)
        {
            _choose = choose;
            _dim = RetroUi.Image(stage, "Dim", null, 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            _content = RetroUi.Window(stage, "설치 마법사", 268, 170, 744, 360);
            RetroUi.Label(_content, "설치할 구성 요소를 하나 고르세요", 18, 0, 8, 728, 30, TextAlignmentOptions.Center, true);
            RetroUi.Label(_content, "이번 판에서만 유효합니다. 숫자 키 1~3으로도 고를 수 있습니다.", 13, 0, 286, 728, 26, TextAlignmentOptions.Center);
            _window = (RectTransform)_content.parent;
            RetroUi.CenterPivot(_window);
            SetVisible(false);
        }

        public bool IsOpen => _window.gameObject.activeSelf;

        /// <summary>카드가 다 나왔는지. 연타하던 클릭이 읽지도 않은 카드를 고르지 않게, 그 전에는 고를 수 없다.</summary>
        public bool IsReady => IsOpen && _elapsed >= FirstCardDelay + CardInterval * (_cards.Count - 1) + CardSeconds;

        public void Show(RunSimulation run, int maxStacks)
        {
            foreach (var card in _cards) UnityEngine.Object.Destroy(card.gameObject);
            _cards.Clear();

            var count = run.AugmentChoices.Count;
            var left = (728 - (count * (CardWidth + 12) - 12)) / 2;
            for (var i = 0; i < count; i++)
            {
                var augment = run.AugmentChoices[i];
                run.AugmentStacks.TryGetValue(augment.id, out var stacks);
                _cards.Add(CreateCard(augment, i, left + i * (CardWidth + 12), stacks, maxStacks));
            }

            _elapsed = 0;
            SetVisible(true);
            Animate(0);
        }

        public void Animate(float deltaTime)
        {
            _elapsed += deltaTime;
            var opened = _elapsed / WindowSeconds;
            _dim.color = new Color(0, 0, 0, DimAlpha * Mathf.Clamp01(opened));
            _window.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, RetroUi.EaseOutBack(opened));
            for (var i = 0; i < _cards.Count; i++)
            {
                var time = (_elapsed - FirstCardDelay - CardInterval * i) / CardSeconds;
                _cards[i].localScale = Vector3.one * Mathf.Max(0, RetroUi.EaseOutBack(time));
            }
        }

        public void Hide() => SetVisible(false);

        private RectTransform CreateCard(AugmentData augment, int index, float x, int stacks, int maxStacks)
        {
            var card = RetroUi.Button(_content, "", x, 48, CardWidth, 230, () => _choose(index));
            RetroUi.Image(card.transform, "Icon", "stat_" + augment.stat, CardWidth / 2 - 32, 18, 64, 64);
            RetroUi.Label(card.transform, augment.displayName, 20, 0, 92, CardWidth, 30, TextAlignmentOptions.Center, true);
            RetroUi.Label(card.transform, augment.description, 14, 14, 126, CardWidth - 28, 66, TextAlignmentOptions.Center);
            RetroUi.Label(card.transform, $"[{index + 1}]  {stacks}/{maxStacks}", 13, 0, 198, CardWidth, 22, TextAlignmentOptions.Center)
                .color = RetroUi.MutedColor;
            var rect = (RectTransform)card.transform;
            RetroUi.CenterPivot(rect);
            return rect;
        }

        private void SetVisible(bool visible)
        {
            _dim.gameObject.SetActive(visible);
            _window.gameObject.SetActive(visible);
        }
    }
}
