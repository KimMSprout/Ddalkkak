using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>파일 하나의 모습. 풀에서 꺼내 Bind로 다시 쓴다.</summary>
    public sealed class RunFileView
    {
        private const float PunchSeconds = 0.12f;

        // 아이콘은 확장자로 정한다. 새 확장자를 쓰려면 Resources/Art/file_확장자.png를 함께 추가한다
        private static readonly string[] NormalNames =
        {
            "최종.doc", "캡처(182).png", "노동요.mp3", "읽지마.txt", "약관동의.pdf", "셀카.jpg",
            "과제_수정3.hwp", "웃긴짤.gif", "견적서.xls", "발표_최종.ppt", "녹음(3).wav", "즐겨찾기.htm",
            "진짜최종.doc", "스크린샷.png", "벨소리.mp3", "새 문서(7).txt", "설명서.pdf", "짤방.jpg",
            "이력서.hwp", "움짤.gif", "가계부.xls", "조별과제.ppt", "효과음.wav", "내홈피.htm"
        };

        private static readonly string[] Ads = { "100만 번째 방문자!\n지금 클릭하세요", "PC가 느린가요?\n무료 검사", "축하합니다!\n경품 당첨" };
        private static readonly Color InfectedColor = new Color32(130, 230, 110, 255);

        private readonly RectTransform _root;
        private readonly Image _icon;
        private readonly TextMeshProUGUI _label;
        private readonly Image _popup;
        private readonly RectTransform _popupBar;
        private readonly TextMeshProUGUI _popupText;
        private readonly Image _hpBack;
        private readonly Image _hpFill;
        private float _punch;
        private float _hpWidth;

        public RunFileView(Transform parent)
        {
            _root = RetroUi.Rect(parent, "File", 0, 0, 0, 0);
            _root.pivot = new Vector2(0.5f, 0.5f);

            _icon = RetroUi.Image(_root, "Icon", null, 0, 0, 0, 0);
            _label = RetroUi.Label(_root, "", 12, 0, 0, 0, 16, TextAlignmentOptions.Center);
            _label.color = Color.white;
            _label.textWrappingMode = TextWrappingModes.NoWrap;

            _popup = RetroUi.Panel(_root, "Popup", "panel_raised", 0, 0, 10, 10);
            _popup.raycastTarget = false;
            var bar = RetroUi.Image(_popup.transform, "TitleBar", null, 5, 5, 0, 22);
            bar.color = RetroUi.TitleColor;
            RetroUi.Label(bar.transform, "광고", 13, 6, 0, 100, 22, bold: true).color = Color.white;
            _popupBar = bar.rectTransform;
            _popupText = RetroUi.Label(_popup.transform, "", 15, 0, 0, 0, 0, TextAlignmentOptions.Center, true);
            _popupText.color = RetroUi.AlertColor;

            _hpBack = RetroUi.Image(_root, "Hp", null, 0, 0, 0, 0);
            _hpBack.color = Color.black;
            _hpFill = RetroUi.Image(_hpBack.transform, "Fill", null, 1, 1, 0, 4);
            _hpFill.color = new Color32(80, 220, 90, 255);
        }

        public void Bind(RunFile file, Transform layer, Vector2 position, float cellSize)
        {
            var width = (float)file.Width * cellSize;
            var height = (float)file.Height * cellSize;
            _root.SetParent(layer, false);
            _root.SetAsLastSibling();
            _root.gameObject.SetActive(true);
            _root.anchoredPosition = position;
            _root.sizeDelta = new Vector2(width, height);
            _root.localScale = Vector3.one;
            _punch = 0;

            var isPopup = file.Kind == FileKind.Popup;
            _popup.gameObject.SetActive(isPopup);
            _icon.gameObject.SetActive(!isPopup);
            _label.gameObject.SetActive(!isPopup);
            if (isPopup) BindPopup(file, width, height);
            else BindIcon(file, width, height);

            _hpWidth = Mathf.Min(width, 120) - 10;
            Place(_hpBack.rectTransform, (width - _hpWidth) / 2, -4, _hpWidth, 6);
            Refresh(file);
        }

        public void Hide() => _root.gameObject.SetActive(false);

        public void Punch() => _punch = PunchSeconds;

        public void Refresh(RunFile file)
        {
            _hpBack.gameObject.SetActive(file.Hp < file.MaxHp);
            _hpFill.rectTransform.sizeDelta = new Vector2((_hpWidth - 2) * Mathf.Clamp01((float)(file.Hp / file.MaxHp)), 4);
            _icon.color = file.IsInfected ? InfectedColor : Color.white;
            _popup.color = file.IsInfected ? InfectedColor : Color.white;
        }

        public void Animate(float deltaTime)
        {
            if (_punch <= 0) return;
            _punch = Mathf.Max(0, _punch - deltaTime);
            _root.localScale = Vector3.one * (1 - 0.18f * _punch / PunchSeconds);
        }

        private void BindIcon(RunFile file, float width, float height)
        {
            var name = file.Kind switch
            {
                FileKind.Normal => Pick(NormalNames, file.Id),
                FileKind.Clock => "시계",
                FileKind.Video => "직캠_4K.mp4",
                FileKind.Zip => "모음집.zip",
                FileKind.Virus => "free.exe",
                FileKind.Encrypted => "비밀.lock",
                _ => ""
            };
            var icon = file.Kind == FileKind.Normal ? name.Substring(name.LastIndexOf('.') + 1) : file.Kind.ToString().ToLowerInvariant();
            _icon.sprite = Art.Get("file_" + icon);
            var size = height - 16;
            Place(_icon.rectTransform, (width - size) / 2, 0, size, size);
            Place(_label.rectTransform, -12, height - 14, width + 24, 16);
            _label.text = name;
        }

        private void BindPopup(RunFile file, float width, float height)
        {
            Place(_popup.rectTransform, 0, 0, width, height);
            Place(_popupBar, 5, 5, width - 10, 22);
            Place(_popupText.rectTransform, 8, 30, width - 16, height - 38);
            _popupText.text = Pick(Ads, file.Id);
        }

        private static string Pick(string[] names, int index) => names[index % names.Length];

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
