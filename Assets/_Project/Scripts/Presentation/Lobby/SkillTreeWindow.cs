using System;
using System.Collections.Generic;
using System.Linq;
using Game.Application;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>
    /// 가운데에서 뻗어 나가는 스킬트리. 살 수 있는 노드의 이웃은 '?'로 보이고, 그 너머는 숨긴다.
    /// </summary>
    public sealed class SkillTreeWindow
    {
        private const float SpacingX = 66;
        private const float SpacingY = 57;
        private const float NodeSize = 38;
        private const float CenterX = 397;
        private const float CenterY = 313; // 위로 5칸, 아래로 4칸

        private static readonly Color OwnedColor = new Color32(255, 214, 70, 255);
        private static readonly Color LockedColor = new Color32(120, 120, 130, 255);
        private static readonly Color HintColor = new Color32(200, 200, 220, 255);

        private enum NodeState
        {
            Hidden,
            Unknown,
            Open,
            Owned
        }

        private sealed class NodeView
        {
            public SkillNodeData Data;
            public Image Panel;
            public Button Button;
            public Image Icon;
            public TextMeshProUGUI Unknown;
            public TextMeshProUGUI Cost;
            public NodeState State;
        }

        private readonly RectTransform _content;
        private readonly GameSession _session;
        private readonly Dictionary<string, NodeView> _nodes = new Dictionary<string, NodeView>();
        private readonly List<(string From, string To, Image Line)> _lines = new List<(string, string, Image)>();
        private readonly TextMeshProUGUI _hint;
        private NodeView _hovered;

        public SkillTreeWindow(RectTransform content, GameSession session, Action<string> buy)
        {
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

            RetroUi.Image(board.transform, "Start", "lobby_control_panel", CenterX - 24, CenterY - 24, 48, 48);
            foreach (var node in session.Data.SkillNodes) _nodes.Add(node.id, CreateNode(board.transform, node, buy));

            var hintBar = RetroUi.Image(board.transform, "HintBar", null, 4, 578, 786, 32);
            hintBar.color = new Color32(0, 0, 0, 200);
            _hint = RetroUi.Label(hintBar.transform, "", 16, 12, 0, 762, 32);
            _hint.color = Color.white;
        }

        public void SetVisible(bool visible) => _content.parent.gameObject.SetActive(visible);

        public void Refresh()
        {
            foreach (var node in _nodes.Values) node.State = GetState(node.Data);
            foreach (var node in _nodes.Values) RefreshNode(node);
            foreach (var (from, to, line) in _lines)
            {
                var fromState = from == MasterData.SkillStart ? NodeState.Owned : _nodes[from].State;
                var toState = _nodes[to].State;
                line.gameObject.SetActive(fromState != NodeState.Hidden && toState != NodeState.Hidden);
                line.color = fromState == NodeState.Owned && toState == NodeState.Owned ? OwnedColor : LockedColor;
            }

            ShowHint();
        }

        private NodeState GetState(SkillNodeData node)
        {
            var progress = _session.Progress;
            var data = _session.Data;
            if (progress.HasSkill(node.id)) return NodeState.Owned;
            if (progress.IsSkillOpen(data, node)) return NodeState.Open;
            return data.SkillNeighbors(node.id).Any(id => progress.IsSkillOpen(data, data.SkillNode(id)))
                ? NodeState.Unknown
                : NodeState.Hidden;
        }

        private void RefreshNode(NodeView node)
        {
            node.Panel.gameObject.SetActive(node.State != NodeState.Hidden);
            if (node.State == NodeState.Hidden) return;

            var cost = _session.Progress.SkillCost(_session.Data, node.Data);
            var affordable = _session.Progress.Storage >= cost;
            node.Icon.gameObject.SetActive(node.State != NodeState.Unknown);
            node.Unknown.gameObject.SetActive(node.State == NodeState.Unknown);
            node.Cost.gameObject.SetActive(node.State == NodeState.Open);
            node.Cost.text = cost.ToString("N0");
            node.Cost.color = affordable ? OwnedColor : HintColor;
            node.Button.interactable = node.State == NodeState.Open && affordable;
            node.Icon.color = node.State == NodeState.Open && !affordable ? new Color(1, 1, 1, 0.45f) : Color.white;
            node.Panel.color = node.State switch
            {
                NodeState.Owned => OwnedColor,
                NodeState.Open => affordable ? Color.white : LockedColor,
                _ => new Color32(70, 70, 90, 255)
            };
        }

        private void ShowHint()
        {
            if (_hovered == null || _hovered.State == NodeState.Hidden)
            {
                _hint.text = "노드에 커서를 올리면 효과를 볼 수 있습니다. 클릭하면 용량을 써서 강화합니다.";
                return;
            }

            var cost = _session.Progress.SkillCost(_session.Data, _hovered.Data);
            _hint.text = _hovered.State switch
            {
                NodeState.Owned => $"{_hovered.Data.displayName}  (강화 완료)",
                NodeState.Open => $"{_hovered.Data.displayName}  -  {RetroUi.Megabytes(cost)}",
                _ => "이어진 노드를 먼저 강화하세요."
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
                Unknown = RetroUi.Label(button.transform, "?", 20, 0, 0, NodeSize, NodeSize, TextAlignmentOptions.Center, true),
                Cost = RetroUi.Label(button.transform, "", 13, NodeSize + 4, 0, 60, NodeSize, TextAlignmentOptions.Left)
            };
            view.Unknown.color = HintColor;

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

        private static Vector2 Position(SkillNodeData node) => new Vector2(node.x * SpacingX, node.y * SpacingY);
    }
}
