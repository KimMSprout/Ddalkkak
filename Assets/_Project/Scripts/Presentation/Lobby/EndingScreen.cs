using System;
using System.Collections.Generic;
using System.Linq;
using Game.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Game.Presentation
{
    /// <summary>엔딩. 화면이 꺼졌다가 부팅 글자가 지나가고, 새 바탕화면에 그동안의 기록이 뜬다.</summary>
    public sealed class EndingScreen
    {
        private const float Margin = 320; // 화면 비율이 달라도 옛 바탕화면이 보이지 않게 무대보다 넓게 덮는다
        private const float ShutSeconds = 0.25f;
        private const float LineSeconds = 0.35f;
        private const float BootStart = 1.1f;
        private const float BootInterval = 0.42f;
        private const float LoadSeconds = 1.6f;
        private const float FlashSeconds = 0.7f;
        private const float FireworkInterval = 0.22f;
        private const float FireworkSeconds = 6;
        private const int BandCount = 24;

        private static readonly Color SkyTop = new Color32(24, 30, 92, 255);
        private static readonly Color SkyBottom = new Color32(236, 122, 150, 255);
        private static readonly Color BootTextColor = new Color32(190, 200, 190, 255);
        private static readonly Color[] FireworkColors =
        {
            new Color32(255, 214, 70, 255), new Color32(255, 110, 110, 255), new Color32(120, 230, 255, 255), new Color32(150, 255, 160, 255)
        };

        private readonly GameSounds _sounds;
        private readonly RectTransform _root;
        private readonly RectTransform _top;
        private readonly RectTransform _bottom;
        private readonly RectTransform _line;
        private readonly GameObject _boot;
        private readonly List<TextMeshProUGUI> _bootLines = new List<TextMeshProUGUI>();
        private readonly ProgressBar _load;
        private readonly GameObject _desktop;
        private readonly RectTransform _window;
        private readonly Image _flash;
        private readonly RunEffects _effects;
        private readonly float _loadStart;
        private float _elapsed;
        private float _nextFirework;

        public EndingScreen(Transform stage, GameSession session, GameSounds sounds, Action onClose)
        {
            _sounds = sounds;
            _root = RetroUi.Rect(stage, "Ending", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            _top = CreateCover("Top", Color.black).rectTransform;
            _bottom = CreateCover("Bottom", Color.black).rectTransform;
            _line = RetroUi.Image(_root, "Line", null, 0, RetroUi.StageHeight / 2 - 2, RetroUi.StageWidth, 4).rectTransform;
            RetroUi.CenterPivot(_line);

            _boot = RetroUi.Rect(_root, "Boot", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight).gameObject;
            string[] lines =
            {
                "Ddalkkak BIOS  v2.0",
                "메모리 검사 .......... 정상",
                "바이러스 검사 ........ 없음",
                "남은 잡동사니 ........ 0개",
                "새 운영체제를 시작합니다"
            };
            foreach (var line in lines) _bootLines.Add(CreateBootLine(line));
            _load = new ProgressBar(_boot.transform, 440, 520, 400, 30, new Color32(70, 160, 255, 255));
            _loadStart = BootStart + BootInterval * lines.Length;

            _desktop = CreateDesktop();
            _window = CreateSummary(session, onClose);
            var effectLayer = RetroUi.Rect(_desktop.transform, "Effects", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            effectLayer.SetSiblingIndex(_window.GetSiblingIndex()); // 불꽃은 창 뒤에서 터진다
            _effects = new RunEffects(effectLayer);
            _flash = CreateCover("Flash", Color.white);
            _flash.raycastTarget = false;

            _boot.SetActive(false);
            _desktop.SetActive(false);
            _sounds.Play(Sound.PowerOff);
            Animate(0);
        }

        public void Close() => Object.Destroy(_root.gameObject);

        public void Animate(float deltaTime)
        {
            var before = _elapsed;
            _elapsed += deltaTime;

            AnimateShutdown();
            if (_elapsed >= BootStart && !_desktop.activeSelf) AnimateBoot(before);

            var desktopStart = _loadStart + LoadSeconds;
            var shown = _elapsed - desktopStart;
            _flash.color = new Color(1, 1, 1, shown < 0 ? 0 : Mathf.Clamp01(1 - shown / FlashSeconds));
            if (shown < 0) return;

            if (!_desktop.activeSelf)
            {
                _boot.SetActive(false);
                _desktop.SetActive(true);
                _sounds.Play(Sound.Boot);
            }

            _window.localScale = Vector3.one * Mathf.Max(0, RetroUi.EaseOutBack((shown - 0.5f) / 0.35f));
            _effects.Update(deltaTime);
            AnimateFireworks(shown);
        }

        /// <summary>옛 모니터가 꺼지듯 위아래가 닫히고, 남은 흰 줄이 점으로 줄어든다.</summary>
        private void AnimateShutdown()
        {
            var shut = Mathf.Clamp01(_elapsed / ShutSeconds);
            var height = (RetroUi.StageHeight / 2 + Margin) * shut * shut;
            _top.sizeDelta = new Vector2(_top.sizeDelta.x, height);
            _bottom.sizeDelta = new Vector2(_bottom.sizeDelta.x, height);
            _bottom.anchoredPosition = new Vector2(-Margin, -(RetroUi.StageHeight + Margin) + height);
            _line.localScale = new Vector3(Mathf.Clamp01(1 - (_elapsed - ShutSeconds) / LineSeconds), 1, 1);
        }

        private void AnimateBoot(float before)
        {
            _boot.SetActive(true);
            for (var i = 0; i < _bootLines.Count; i++)
            {
                var time = BootStart + BootInterval * i;
                _bootLines[i].gameObject.SetActive(_elapsed >= time);
                if (before < time && _elapsed >= time) _sounds.Play(Sound.Beep, i == _bootLines.Count - 1 ? 1.5f : 1);
            }

            if (before < _loadStart && _elapsed >= _loadStart) _sounds.Play(Sound.Install);
            _load.Set((_elapsed - _loadStart) / LoadSeconds);
        }

        private void AnimateFireworks(float shown)
        {
            if (shown < _nextFirework || shown > FireworkSeconds) return;

            _nextFirework = shown + FireworkInterval;
            var position = new Vector2(Random.Range(80f, RetroUi.StageWidth - 80), -Random.Range(60f, 420f));
            var color = FireworkColors[Random.Range(0, FireworkColors.Length)];
            _effects.Burst(position, 22, color);
            _effects.Strike(position, 12, color);
            _sounds.Play(Sound.Break, Random.Range(0.6f, 1.1f), 0.5f);
        }

        private Image CreateCover(string name, Color color)
        {
            var cover = RetroUi.Image(_root, name, null, -Margin, -Margin, RetroUi.StageWidth + Margin * 2, RetroUi.StageHeight + Margin * 2);
            cover.color = color;
            cover.raycastTarget = true; // 뒤의 로비를 누르지 못하게 한다
            return cover;
        }

        private TextMeshProUGUI CreateBootLine(string text)
        {
            var label = RetroUi.Label(_boot.transform, text, 24, 340, 220 + _bootLines.Count * 46, 700, 40);
            label.color = BootTextColor;
            return label;
        }

        /// <summary>노을빛 새 바탕화면. 띠를 겹쳐 옛날식 그러데이션을 만든다.</summary>
        private GameObject CreateDesktop()
        {
            var desktop = RetroUi.Rect(_root, "Desktop", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            var height = (RetroUi.StageHeight + Margin * 2) / BandCount;
            for (var i = 0; i < BandCount; i++)
            {
                var band = RetroUi.Image(desktop, "Band", null, -Margin, -Margin + i * height, RetroUi.StageWidth + Margin * 2, height + 1);
                band.color = Color.Lerp(SkyTop, SkyBottom, (float)i / (BandCount - 1));
            }

            return desktop.gameObject;
        }

        private RectTransform CreateSummary(GameSession session, Action onClose)
        {
            var content = RetroUi.Window(_desktop.transform, "OS 업그레이드", 390, 150, 500, 400);
            RetroUi.Label(content, "업그레이드 완료!", 38, 0, 18, 484, 56, TextAlignmentOptions.Center, true).color = RetroUi.TitleColor;
            RetroUi.Label(content, "PC가 새것처럼 깨끗해졌습니다.", 16, 0, 78, 484, 28, TextAlignmentOptions.Center);

            var panel = RetroUi.Panel(content, "Records", "panel_sunken", 62, 118, 360, 130);
            var skills = session.Data.SkillNodes.Count(node => session.Progress.HasSkill(node.id));
            AddRecord(panel.transform, 0, "한 판 최고 기록", RetroUi.Megabytes(session.Profile.BestReward));
            AddRecord(panel.transform, 1, "강화한 스킬", $"{skills} / {session.Data.SkillNodes.Count}");
            AddRecord(panel.transform, 2, "설치한 프로그램", $"{session.Data.Programs.Count} / {session.Data.Programs.Count}");

            RetroUi.Label(content, "플레이해 주셔서 감사합니다!", 16, 0, 262, 484, 28, TextAlignmentOptions.Center, true);
            RetroUi.Button(content, "계속 정리하기", 152, 300, 180, 38, onClose);
            var window = (RectTransform)content.parent;
            RetroUi.CenterPivot(window);
            return window;
        }

        private static void AddRecord(Transform panel, int row, string name, string value)
        {
            RetroUi.Label(panel, name, 16, 20, 10 + row * 38, 170, 34);
            RetroUi.Label(panel, value, 18, 170, 10 + row * 38, 170, 34, TextAlignmentOptions.Right, true);
        }
    }
}
