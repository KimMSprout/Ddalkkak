using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>파일 하나의 모습. 풀에서 꺼내 Bind로 다시 쓴다.</summary>
    public sealed class RunFileView
    {
        private const float AutoPunchSeconds = 0.12f;
        private const float ClickPunchSeconds = 0.2f;
        private const float FlashSeconds = 0.12f;
        private const float SwellSeconds = 0.08f;
        private const float AutoFlashAlpha = 0.4f;
        private const float ClickFlashAlpha = 0.95f;

        // 아이콘은 확장자로 정한다. 새 확장자를 쓰려면 Resources/Art/file_확장자.png를 함께 추가한다
        private static readonly string[] NormalNames =
        {
            "최종.doc", "캡처(182).png", "노동요.mp3", "읽지마.txt", "약관동의.pdf", "셀카.jpg",
            "과제_수정3.hwp", "웃긴짤.gif", "견적서.xls", "발표_최종.ppt", "녹음(3).wav", "즐겨찾기.htm",
            "진짜최종.doc", "스크린샷.png", "벨소리.mp3", "새 문서(7).txt", "설명서.pdf", "짤방.jpg",
            "이력서.hwp", "움짤.gif", "가계부.xls", "조별과제.ppt", "효과음.wav", "내홈피.htm"
        };

        private static readonly string[] Ads = { "100만 번째 방문자!\n지금 클릭하세요", "PC가 느린가요?\n무료 검사", "축하합니다!\n경품 당첨" };
        private static readonly Color GoldenColor = new Color32(255, 225, 90, 255);
        private static readonly Color InfectedColor = new Color32(130, 230, 110, 255);

        private readonly RectTransform _root;
        private readonly Image _icon;
        private readonly TextMeshProUGUI _label;
        private readonly Image _popup;
        private readonly RectTransform _popupBar;
        private readonly TextMeshProUGUI _popupText;
        private readonly Image _flash;
        private readonly Image _hpBack;
        private readonly Image _hpFill;
        private float _reaction; // 큰 파일일수록 약하게 반응한다. 넓은 면이 연타마다 번쩍이면 눈이 아프다
        private float _flashAlpha;
        private float _swell;
        private float _punch;
        private bool _isClickPunch;
        private float _tilt;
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

            _flash = RetroUi.Image(_root, "Flash", null, 0, 0, 0, 0);
            _flash.material = Art.Silhouette;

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
            _reaction = Mathf.Min(1, 1.2f / (float)file.Width);
            _punch = 0;
            ApplyPunch(0);
            SetFlash(0);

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

        public Vector2 Position => _root.anchoredPosition;

        /// <summary>작아지고 돌면서 한 점으로 빨려 들어간다.</summary>
        /// <param name="time">출발하면 0, 도착하면 1.</param>
        public void Suck(Vector2 from, Vector2 to, float time)
        {
            var pull = time * time;
            var angle = pull * 200; // 가까워질수록 빠르게 감긴다
            _root.anchoredPosition = to + (Vector2)(Quaternion.Euler(0, 0, angle) * (from - to)) * (1 - pull);
            _root.localRotation = Quaternion.Euler(0, 0, angle * 2);
            _root.localScale = Vector3.one * Mathf.Lerp(1, 0.15f, pull);
            SetFlash(0);
        }

        public void Hide() => _root.gameObject.SetActive(false);

        /// <summary>하얗게 번쩍인다. 자동 피해는 살짝 움츠러들고, 클릭은 크게 찌그러지며 흔들린다.</summary>
        public void Punch(bool isClick)
        {
            SetFlash(Mathf.Max(_flashAlpha, (isClick ? ClickFlashAlpha : AutoFlashAlpha) * _reaction));
            if (!isClick && _isClickPunch && _punch > 0) return; // 클릭 반응이 자동 피해에 덮이지 않게 한다

            _isClickPunch = isClick;
            _punch = isClick ? ClickPunchSeconds : AutoPunchSeconds;
            _tilt = Random.value < 0.5f ? -1 : 1;
            ApplyPunch(1);
        }

        public void Refresh(RunFile file)
        {
            _hpBack.gameObject.SetActive(file.Hp < file.MaxHp);
            _hpFill.rectTransform.sizeDelta = new Vector2((_hpWidth - 2) * Mathf.Clamp01((float)(file.Hp / file.MaxHp)), 4);
            _icon.color = file.IsInfected ? InfectedColor : Color.white;
            _popup.color = file.IsInfected ? InfectedColor : Color.white;
        }

        public void Animate(float deltaTime)
        {
            if (_flashAlpha > 0) SetFlash(Mathf.Max(0, _flashAlpha - ClickFlashAlpha * deltaTime / FlashSeconds));
            if (_punch <= 0) return;
            _punch = Mathf.Max(0, _punch - deltaTime);
            ApplyPunch(_punch / (_isClickPunch ? ClickPunchSeconds : AutoPunchSeconds));
        }

        private void SetFlash(float alpha)
        {
            _flashAlpha = alpha;
            _flash.enabled = alpha > 0;
            _flash.color = new Color(1, 1, 1, alpha);
        }

        /// <param name="remaining">맞은 순간이 1, 끝나면 0.</param>
        private void ApplyPunch(float remaining)
        {
            if (!_isClickPunch)
            {
                _root.localScale = Vector3.one * (1 - 0.1f * _reaction * remaining);
                _root.localRotation = Quaternion.identity;
                return;
            }

            // 찌그러졌다가 한 번 튀어 오르고 제자리로 돌아온다
            var swing = Mathf.Cos((1 - remaining) * Mathf.PI * 1.5f) * remaining * _reaction;
            _root.localScale = new Vector3(1 + 0.12f * swing, 1 - 0.3f * swing, 1);
            _root.localRotation = Quaternion.Euler(0, 0, _tilt * 9 * swing);
        }

        /// <summary>부서지기 시작한다. AnimateDeath가 true를 돌려주면 조각을 뿌리고 숨긴다.</summary>
        public void Die()
        {
            _swell = SwellSeconds;
            _label.gameObject.SetActive(false);
            _hpBack.gameObject.SetActive(false);
            SetFlash(_reaction);
        }

        /// <returns>다 부풀어서 터질 때가 되면 true.</returns>
        public bool AnimateDeath(float deltaTime)
        {
            _swell -= deltaTime;
            _root.localScale = Vector3.one * Mathf.Lerp(1 + 0.35f * _reaction, 1, _swell / SwellSeconds);
            return _swell <= 0;
        }

        public void Shatter(RunEffects effects)
        {
            var isPopup = _popup.gameObject.activeSelf;
            var target = isPopup ? _popup.rectTransform : _icon.rectTransform;
            var size = target.sizeDelta;
            var topLeft = _root.anchoredPosition + new Vector2(-_root.sizeDelta.x / 2, _root.sizeDelta.y / 2) + target.anchoredPosition;
            var center = topLeft + new Vector2(size.x, -size.y) / 2;
            if (isPopup) effects.ShatterWindow(center, size, _popup.color);
            else effects.ShatterIcon(_icon.sprite, center, size, _icon.color);
        }

        private void BindIcon(RunFile file, float width, float height)
        {
            var name = file.Kind switch
            {
                FileKind.Normal when file.IsGolden => "대용량.iso",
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
            _flash.sprite = _icon.sprite;
            Place(_flash.rectTransform, (width - size) / 2, 0, size, size);
            Place(_label.rectTransform, -12, height - 14, width + 24, 16);
            _label.text = name;
            _label.color = file.IsGolden ? GoldenColor : Color.white;
        }

        private void BindPopup(RunFile file, float width, float height)
        {
            Place(_popup.rectTransform, 0, 0, width, height);
            _flash.sprite = null;
            Place(_flash.rectTransform, 0, 0, width, height);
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
