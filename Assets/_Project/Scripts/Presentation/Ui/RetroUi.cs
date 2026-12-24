using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>
    /// 레트로 OS풍 UI를 만드는 도구. 모든 화면은 1280×720 무대 안에 놓이고,
    /// 위치는 부모의 왼쪽 위에서 잰 (x, y)와 크기로 지정한다.
    /// </summary>
    public static class RetroUi
    {
        public const float StageWidth = 1280;
        public const float StageHeight = 720;
        public const float TaskbarHeight = 40;

        private const float TitleBarHeight = 26;

        public static readonly Color TitleColor = new Color32(0, 0, 128, 255);
        public static readonly Color TextColor = Color.black;
        public static readonly Color MutedColor = new Color32(96, 96, 96, 255);
        public static readonly Color AlertColor = new Color32(190, 20, 20, 255);
        public static readonly Color DesktopColor = new Color32(0, 128, 128, 255);

        public static RectTransform CreateStage(Transform owner)
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(owner, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = Camera.main;
            canvas.planeDistance = 5;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(StageWidth, StageHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(owner, false);

            var stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
            stage.SetParent(canvasObject.transform, false);
            stage.sizeDelta = new Vector2(StageWidth, StageHeight);
            return stage;
        }

        public static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }

        /// <summary>보이는 위치는 그대로 두고 기준점만 가운데로 옮긴다. 가운데를 중심으로 키우고 줄일 때 쓴다.</summary>
        public static void CenterPivot(RectTransform rect)
        {
            rect.anchoredPosition += Vector2.Scale(new Vector2(0.5f, 0.5f) - rect.pivot, rect.sizeDelta);
            rect.pivot = new Vector2(0.5f, 0.5f);
        }

        /// <summary>0에서 1로 가며 끝에서 살짝 넘쳤다가 돌아온다.</summary>
        public static float EaseOutBack(float time)
        {
            var t = Mathf.Clamp01(time) - 1;
            return 1 + 2.7f * t * t * t + 1.7f * t * t;
        }

        public static Image Image(Transform parent, string name, string sprite, float x, float y, float width, float height)
        {
            var image = Rect(parent, name, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = sprite == null ? null : Art.Get(sprite);
            image.raycastTarget = false;
            return image;
        }

        /// <param name="sprite">panel_raised, panel_sunken, panel_pressed 중 하나.</param>
        public static Image Panel(Transform parent, string name, string sprite, float x, float y, float width, float height)
        {
            var image = Image(parent, name, sprite, x, y, width, height);
            image.type = UnityEngine.UI.Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.5f; // 테두리를 2배로 굵게
            image.raycastTarget = true;
            return image;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, float x, float y, float width, float height,
            TextAlignmentOptions alignment = TextAlignmentOptions.Left, bool bold = false)
        {
            var label = Rect(parent, "Label", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = bold ? Art.Bold : Art.Regular;
            label.fontSize = size;
            label.color = TextColor;
            label.alignment = alignment;
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal;
            label.text = text;
            return label;
        }

        public static Button Button(Transform parent, string text, float x, float y, float width, float height, Action onClick)
        {
            var panel = Panel(parent, "Button_" + text, "panel_raised", x, y, width, height);
            var button = panel.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState { pressedSprite = Art.Get("panel_pressed") };
            // Space가 마지막에 누른 버튼을 다시 누르지 않게 한다
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                EventSystem.current.SetSelectedGameObject(null);
                onClick();
            });

            if (!string.IsNullOrEmpty(text)) Label(panel.transform, text, 16, 0, 0, width, height, TextAlignmentOptions.Center);
            return button;
        }

        public static void SetEnabled(Button button, bool enabled)
        {
            button.interactable = enabled;
            var label = button.GetComponentInChildren<TextMeshProUGUI>();
            if (label != null) label.color = enabled ? TextColor : MutedColor;
        }

        /// <summary>제목 표시줄이 있는 창을 만들고 내용을 넣을 영역을 돌려준다. 창 자체는 내용의 부모다.</summary>
        public static RectTransform Window(Transform parent, string title, float x, float y, float width, float height, Action onClose = null)
        {
            var window = Panel(parent, "Window_" + title, "panel_raised", x, y, width, height);
            var bar = Image(window.transform, "TitleBar", null, 5, 5, width - 10, TitleBarHeight);
            bar.color = TitleColor;
            Label(bar.transform, title, 15, 8, 0, width - 60, TitleBarHeight, bold: true).color = Color.white;
            if (onClose != null) Button(window.transform, "×", width - 30, 8, 21, 20, onClose);

            var top = TitleBarHeight + 8;
            return Rect(window.transform, "Content", 8, top, width - 16, height - top - 8);
        }

        public static TMP_InputField InputField(Transform parent, float x, float y, float width, float height, int maxLength, bool password)
        {
            var panel = Panel(parent, "InputField", "panel_sunken", x, y, width, height);
            var viewport = Rect(panel.transform, "Viewport", 8, 2, width - 16, height - 4);
            viewport.gameObject.AddComponent<RectMask2D>();
            var text = Label(viewport, "", 18, 0, 0, width - 16, height - 4);

            panel.gameObject.SetActive(false); // 필요한 참조를 다 넣은 뒤에 켜야 한다
            var input = panel.gameObject.AddComponent<TMP_InputField>();
            input.textViewport = viewport;
            input.textComponent = text;
            input.fontAsset = text.font;
            input.pointSize = 18;
            input.characterLimit = maxLength;
            input.customCaretColor = true;
            input.caretColor = Color.black;
            input.contentType = password ? TMP_InputField.ContentType.Password : TMP_InputField.ContentType.Standard;
            panel.gameObject.SetActive(true);
            return input;
        }

        public static string Megabytes(long amount) => $"{amount:N0} MB";
    }
}
