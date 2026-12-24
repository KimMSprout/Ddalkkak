using System;
using System.Collections.Generic;
using Game.Application;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>
    /// 가운데에서 뻗어 나가는 스킬트리. 갈 길을 미리 정할 수 있도록 아직 잠긴 노드도 흐리게 보여 주고 설명을 띄운다.
    /// </summary>
    public sealed class SkillTreeWindow
    {
        private const float SpacingX = 66;
        private const float SpacingY = 52;
        private const float NodeSize = 38;
        private const float CenterX = 397;
        private const float CenterY = 289; // 위아래로 5칸씩
        private const float PopSeconds = 0.35f;
        private const float LightSeconds = 0.3f;

        private static readonly Color OwnedColor = new Color32(255, 214, 70, 255);
        private static readonly Color LineColor = new Color32(120, 120, 130, 255);
        private static readonly Color ExpensiveColor = new Color32(120, 120, 130, 255); // 열렸지만 용량이 모자란 노드
        private static readonly Color LockedColor = new Color32(84, 84, 116, 255);
        private static readonly Color HintColor = new Color32(200, 200, 220, 255);

        private enum NodeState
        {
            Locked,
            Open,
            Owned
        }

        private sealed class NodeView
        {
            public SkillNodeData Data;
            public Image Panel;
            public Button Button;
            public Image Icon;
            public TextMeshProUGUI Cost;
            public NodeState State;
            public float Pop; // 튀어 오르는 연출이 남은 시간
            public float Dark; // 빛이 닿아 켜질 때까지 남은 시간
        }

        private readonly RectTransform _content;
        private readonly GameSession _session;
        private readonly Dictionary<string, NodeView> _nodes = new Dictionary<string, NodeView>();
        private readonly List<(string From, string To, Image Line)> _lines = new List<(string, string, Image)>();
        private readonly TextMeshProUGUI _hint;
        private readonly List<(RectTransform Rect, Vector2 From, Vector2 To)> _lights = new List<(RectTransform, Vector2, Vector2)>();
        private readonly GameSounds _sounds;
        private readonly RectTransform _lightLayer;
        private readonly RunEffects _effects;
        private NodeView _hovered;
        private float _lightTime;
        private bool _hasStates;

        public SkillTreeWindow(RectTransform content, GameSession session, GameSounds sounds, Action<string> buy)
        {
            _sounds = sounds;
            _content = content;
            _session = session;

            var board = RetroUi.Panel(content, "Board", "panel_sunken", 0, 0, 794, 614);
            board.color = new Color32(24, 24, 56, 255);

            foreach (var node in session.Data.SkillNodes)
            {
                foreach (var link in node.links)
                {
                    var from = link == MasterData.SkillStart ? Vector2.zero : Position(session.Data.SkillNode(link));
                    _lines.Add((link, node.id, CreateLine(board.transform, from, Position(node))));
                }
            }

            _lightLayer = RetroUi.Rect(board.transform, "Lights", 0, 0, 794, 614);
            RetroUi.Image(board.transform, "Start", "lobby_control_panel", CenterX - 24, CenterY - 24, 48, 48);
            foreach (var node in session.Data.SkillNodes) _nodes.Add(node.id, CreateNode(board.transform, node, buy));

            _effects = new RunEffects(RetroUi.Rect(board.transform, "Effects", 0, 0, 794, 614));
            var hintBar = RetroUi.Image(board.transform, "HintBar", null, 4, 578, 786, 32);
            hintBar.color = new Color32(0, 0, 0, 200);
            _hint = RetroUi.Label(hintBar.transform, "", 16, 12, 0, 762, 32);
            _hint.color = Color.white;
        }

        public void SetVisible(bool visible) => _content.parent.gameObject.SetActive(visible);

        public void Refresh()
        {
            NodeView bought = null;
            foreach (var node in _nodes.Values)
            {
                var state = GetState(node.Data);
                if (_hasStates && state == NodeState.Owned && node.State != NodeState.Owned) bought = node;
                if (_hasStates && state == NodeState.Open && node.State == NodeState.Locked) node.Dark = LightSeconds;
                node.State = state;
            }

            _hasStates = true;
            if (bought != null) Celebrate(bought);
            foreach (var node in _nodes.Values) RefreshNode(node);
            foreach (var (from, to, line) in _lines)
            {
                var fromState = from == MasterData.SkillStart ? NodeState.Owned : _nodes[from].State;
                var toState = _nodes[to].State;
                if (fromState == NodeState.Owned && toState == NodeState.Owned) line.color = OwnedColor;
                else line.color = fromState == NodeState.Locked || toState == NodeState.Locked ? LockedColor : LineColor;
            }

            ShowHint();
        }

        public void Animate(float deltaTime)
        {
            _effects.Update(deltaTime);
            AnimateLights(deltaTime);
            foreach (var node in _nodes.Values)
            {
                if (node.Dark > 0)
                {
                    node.Dark -= deltaTime;
                    if (node.Dark > 0) continue;
                    node.Pop = PopSeconds;
                    RefreshNode(node);
                    _sounds.Play(Sound.Unlock);
                }

                if (node.Pop <= 0) continue;
                node.Pop = Mathf.Max(0, node.Pop - deltaTime);
                node.Panel.rectTransform.localScale = Vector3.one * (1 + 0.6f * node.Pop / PopSeconds);
            }
        }

        /// <summary>산 노드가 튀어 오르고, 새로 열린 이웃으로 빛이 흘러간다.</summary>
        private void Celebrate(NodeView node)
        {
            var from = Point(node.Data);
            node.Pop = PopSeconds;
            _effects.Burst(from, 24, OwnedColor);
            _effects.Strike(from, NodeSize / 2, OwnedColor);
            _sounds.Play(Sound.Buy);

            ClearLights();
            foreach (var id in _session.Data.SkillNeighbors(node.Data.id))
            {
                if (_nodes[id].Dark <= 0) continue;
                var light = RetroUi.Image(_lightLayer, "Light", null, 0, 0, 12, 12);
                light.color = OwnedColor;
                light.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                light.rectTransform.anchoredPosition = from;
                _lights.Add((light.rectTransform, from, Point(_nodes[id].Data)));
            }
        }

        private void AnimateLights(float deltaTime)
        {
            if (_lights.Count == 0) return;

            _lightTime += deltaTime / LightSeconds;
            foreach (var (rect, from, to) in _lights) rect.anchoredPosition = Vector2.Lerp(from, to, _lightTime);
            if (_lightTime >= 1) ClearLights();
        }

        private void ClearLights()
        {
            foreach (var light in _lights) UnityEngine.Object.Destroy(light.Rect.gameObject);
            _lights.Clear();
            _lightTime = 0;
        }

        private NodeState GetState(SkillNodeData node)
        {
            if (_session.Progress.HasSkill(node.id)) return NodeState.Owned;
            return _session.Progress.IsSkillOpen(_session.Data, node) ? NodeState.Open : NodeState.Locked;
        }

        private void RefreshNode(NodeView node)
        {
            var cost = _session.Progress.SkillCost(_session.Data, node.Data);
            var affordable = _session.Progress.Storage >= cost;
            var state = node.Dark > 0 ? NodeState.Locked : node.State;
            node.Cost.gameObject.SetActive(state == NodeState.Open);
            node.Cost.text = cost.ToString("N0");
            node.Cost.color = affordable ? OwnedColor : HintColor;
            node.Button.interactable = state == NodeState.Open && affordable;
            node.Icon.color = state switch
            {
                NodeState.Locked => new Color(1, 1, 1, 0.5f),
                NodeState.Open when !affordable => new Color(1, 1, 1, 0.6f),
                _ => Color.white
            };
            node.Panel.color = state switch
            {
                NodeState.Owned => OwnedColor,
                NodeState.Open => affordable ? Color.white : ExpensiveColor,
                _ => LockedColor
            };
        }

        private void ShowHint()
        {
            if (_hovered == null)
            {
                _hint.text = "노드에 커서를 올리면 효과를 볼 수 있습니다. 클릭하면 용량을 써서 강화합니다.";
                return;
            }

            var cost = _session.Progress.SkillCost(_session.Data, _hovered.Data);
            _hint.text = _hovered.State switch
            {
                NodeState.Owned => $"{_hovered.Data.displayName}  (강화 완료)",
                NodeState.Open => $"{_hovered.Data.displayName}  -  {RetroUi.Megabytes(cost)}",
                _ => $"{_hovered.Data.displayName}  (잠김: 이어진 노드를 먼저 강화)"
            };
        }

        private NodeView CreateNode(Transform board, SkillNodeData node, Action<string> buy)
        {
            var position = Position(node);
            var button = RetroUi.Button(board, "", CenterX + position.x - NodeSize / 2, CenterY - position.y - NodeSize / 2,
                NodeSize, NodeSize, () => buy(node.id));
            var view = new NodeView
            {
                Data = node,
                Button = button,
                Panel = button.GetComponent<Image>(),
                Icon = RetroUi.Image(button.transform, "Icon", "stat_" + node.stat, 5, 5, 28, 28),
                Cost = RetroUi.Label(button.transform, "", 13, NodeSize + 4, 0, 60, NodeSize, TextAlignmentOptions.Left)
            };

            RetroUi.CenterPivot(view.Panel.rectTransform);

            var hover = button.gameObject.AddComponent<HoverArea>();
            hover.Entered += () => SetHovered(view);
            hover.Exited += () => SetHovered(null);
            return view;
        }

        private void SetHovered(NodeView node)
        {
            _hovered = node;
            ShowHint();
        }

        private static Image CreateLine(Transform board, Vector2 from, Vector2 to)
        {
            var line = RetroUi.Image(board, "Line", null, 0, 0, Vector2.Distance(from, to), 4);
            var middle = (from + to) / 2;
            line.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            line.rectTransform.anchoredPosition = new Vector2(CenterX + middle.x, -(CenterY - middle.y));
            line.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(to.y - from.y, to.x - from.x) * Mathf.Rad2Deg);
            return line;
        }

        /// <summary>판의 왼쪽 위에서 잰 노드의 가운데.</summary>
        private static Vector2 Point(SkillNodeData node) => Position(node) + new Vector2(CenterX, -CenterY);

        private static Vector2 Position(SkillNodeData node) => new Vector2(node.x * SpacingX, node.y * SpacingY);
    }
}
