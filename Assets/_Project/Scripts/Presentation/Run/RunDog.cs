using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>길잡이 강아지. 걸어 다니며 파일을 물고, 가끔 노란 말풍선으로 말을 건다.</summary>
    public sealed class RunDog
    {
        private const float Width = 84;
        private const float Height = 74;
        private const float StepSeconds = 0.08f;
        private const float SitDelay = 0.15f;
        private const float BiteSeconds = 0.18f;
        private const float BiteDistance = 16;
        private const float BubbleWidth = 170;
        private const float BubbleHeight = 48;
        private const float TailSize = 16;
        private const float TalkSeconds = 2.5f;
        private const float QuietSeconds = 7;
        private const float PopSeconds = 0.15f;

        private static readonly Color BubbleColor = new Color32(255, 255, 204, 255);
        private static readonly string[] WalkFrames = { "dog_walk1", "dog_walk2", "dog_walk3", "dog_walk4" };
        private static readonly string[] Lines =
        {
            "안녕하세요?\n정리를 도와드릴게요!", "멍! 이 파일은\n필요 없으시죠?", "최종.doc이\n또 있네요...",
            "냠냠.\n용량을 확보했습니다.", "바탕화면이\n꽉 찼어요!", "백업은\n해 두셨나요?"
        };

        private readonly RectTransform _root;
        private readonly Image _body;
        private readonly RectTransform _bubble;
        private readonly RectTransform _tail;
        private readonly TextMeshProUGUI _text;
        private readonly float _boardWidth;
        private Vector2 _position;
        private float _facing = 1;
        private float _walk;
        private float _still = SitDelay;
        private float _bite;
        private float _talk;
        private int _line;

        public RunDog(RectTransform layer, Vector2 position)
        {
            _boardWidth = layer.sizeDelta.x;
            _position = position;
            _root = RetroUi.Rect(layer, "Dog", 0, 0, 0, 0);
            _body = RetroUi.Image(_root, "Body", "dog_sit", 0, 0, Width, Height);
            _body.rectTransform.pivot = new Vector2(0.5f, 0.5f);

            _bubble = RetroUi.Rect(_root, "Bubble", 0, 0, BubbleWidth, BubbleHeight);
            _bubble.pivot = new Vector2(0.5f, 0);
            // 네 귀퉁이를 비운 십자 모양 두 겹으로 둥근 말풍선을 만든다
            AddBox(Color.black, 3, 0);
            AddBox(Color.black, 0, 3);
            AddBox(BubbleColor, 3, 2);
            AddBox(BubbleColor, 2, 3);
            _tail = RetroUi.Image(_bubble, "Tail", "bubble_tail", 0, BubbleHeight - 2, TailSize, TailSize).rectTransform;
            _text = RetroUi.Label(_bubble, "", 13, 4, 0, BubbleWidth - 8, BubbleHeight, TextAlignmentOptions.Center);
            Talk();
            Update(0, position);
        }

        public void Bite(Vector2 target)
        {
            _bite = BiteSeconds;
            if (Mathf.Abs(target.x - _position.x) > 1) _facing = Mathf.Sign(target.x - _position.x);
        }

        public void Update(float deltaTime, Vector2 position)
        {
            var moved = position - _position;
            _position = position;
            _root.anchoredPosition = position;
            if (Mathf.Abs(moved.x) > 0.5f) _facing = Mathf.Sign(moved.x);

            _walk += deltaTime;
            _still = moved.sqrMagnitude > 0.01f ? 0 : _still + deltaTime;
            _bite = Mathf.Max(0, _bite - deltaTime);
            _body.sprite = Art.Get(CurrentFrame());

            // 물 때는 앞으로 덤벼들었다가 돌아온다
            var lunge = Mathf.Sin(_bite / BiteSeconds * Mathf.PI);
            _body.rectTransform.anchoredPosition = new Vector2(_facing * BiteDistance * lunge, 0);
            _body.rectTransform.localScale = new Vector3(_facing * (1 + 0.12f * lunge), 1 - 0.12f * lunge, 1);

            AnimateBubble(deltaTime);
        }

        private string CurrentFrame()
        {
            if (_bite > 0) return "dog_bite";
            if (_still >= SitDelay) return "dog_sit"; // 잠깐 멈칫한 것으로는 앉지 않는다
            return WalkFrames[(int)(_walk / StepSeconds) % WalkFrames.Length];
        }

        private void AnimateBubble(float deltaTime)
        {
            _talk += deltaTime;
            if (_talk >= TalkSeconds + QuietSeconds) Talk();

            var isTalking = _talk < TalkSeconds;
            _bubble.gameObject.SetActive(isTalking);
            if (!isTalking) return;

            // 화면 밖으로 나가지 않게 좌우로 밀고, 위쪽이 좁으면 강아지 아래에 띄운다
            var x = Mathf.Clamp(_position.x, BubbleWidth / 2, _boardWidth - BubbleWidth / 2) - _position.x;
            var isBelow = -_position.y < Height / 2 + TailSize + BubbleHeight;
            _bubble.anchoredPosition = new Vector2(x, isBelow ? -Height / 2 - BubbleHeight : Height / 2 + TailSize - 4);
            _tail.gameObject.SetActive(!isBelow);
            _tail.anchoredPosition = new Vector2(Mathf.Clamp(BubbleWidth / 2 - x - TailSize, 6, BubbleWidth - TailSize - 6), _tail.anchoredPosition.y);
            _bubble.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1, RetroUi.EaseOutBack(_talk / PopSeconds));
        }

        private void Talk()
        {
            _talk = 0;
            _text.text = Lines[_line];
            _line = (_line + 1) % Lines.Length;
        }

        private void AddBox(Color color, float insetX, float insetY) =>
            RetroUi.Image(_bubble, "Box", null, insetX, insetY, BubbleWidth - insetX * 2, BubbleHeight - insetY * 2).color = color;
    }
}
