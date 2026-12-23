using System;
using System.Collections.Generic;
using Game.Domain;
using TMPro;
using UnityEngine;

namespace Game.Presentation
{
    public sealed class AugmentWindow
    {
        private const float CardWidth = 226;

        private readonly RectTransform _content;
        private readonly Action<int> _choose;
        private readonly List<GameObject> _cards = new List<GameObject>();

        public AugmentWindow(Transform stage, Action<int> choose)
        {
            _choose = choose;
            _content = RetroUi.Window(stage, "설치 마법사", 268, 170, 744, 360);
            RetroUi.Label(_content, "설치할 구성 요소를 하나 고르세요", 18, 0, 8, 728, 30, TextAlignmentOptions.Center, true);
            RetroUi.Label(_content, "이번 판에서만 유효합니다. 숫자 키 1~3으로도 고를 수 있습니다.", 13, 0, 286, 728, 26, TextAlignmentOptions.Center);
            SetVisible(false);
        }

        public void Show(RunSimulation run, int maxStacks)
        {
            foreach (var card in _cards) UnityEngine.Object.Destroy(card);
            _cards.Clear();

            var count = run.AugmentChoices.Count;
            var left = (728 - (count * (CardWidth + 12) - 12)) / 2;
            for (var i = 0; i < count; i++)
            {
                var augment = run.AugmentChoices[i];
                run.AugmentStacks.TryGetValue(augment.id, out var stacks);
                _cards.Add(CreateCard(augment, i, left + i * (CardWidth + 12), stacks, maxStacks));
            }

            SetVisible(true);
        }

        public void Hide() => SetVisible(false);

        private GameObject CreateCard(AugmentData augment, int index, float x, int stacks, int maxStacks)
        {
            var card = RetroUi.Button(_content, "", x, 48, CardWidth, 230, () => _choose(index));
            RetroUi.Image(card.transform, "Icon", "stat_" + augment.stat, CardWidth / 2 - 32, 18, 64, 64);
            RetroUi.Label(card.transform, augment.displayName, 20, 0, 92, CardWidth, 30, TextAlignmentOptions.Center, true);
            RetroUi.Label(card.transform, augment.description, 14, 14, 126, CardWidth - 28, 66, TextAlignmentOptions.Center);
            RetroUi.Label(card.transform, $"[{index + 1}]  {stacks}/{maxStacks}", 13, 0, 198, CardWidth, 22, TextAlignmentOptions.Center)
                .color = RetroUi.MutedColor;
            return card.gameObject;
        }

        private void SetVisible(bool visible) => _content.parent.gameObject.SetActive(visible);
    }
}
