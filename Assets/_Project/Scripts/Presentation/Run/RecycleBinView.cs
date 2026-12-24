using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>파일을 소용돌이로 빨아들이고 용량을 뿜는 휴지통.</summary>
    public sealed class RecycleBinView
    {
        private const float Size = 104;
        private const float PopSeconds = 0.18f;
        private const float SuckSeconds = 0.5f;
        private const float SuckDelay = 0.045f; // 가까운 파일부터 차례로 들어간다
        private const float LeaveSeconds = 0.4f;
        private const int SwirlCount = 24;
        private const int MaxSemitones = 12;

        private readonly GameSounds _sounds;
        private readonly RectTransform _root;
        private readonly Image _icon;
        private readonly List<Image> _swirl = new List<Image>();
        private readonly List<(RunFileView View, Vector2 From)> _files = new List<(RunFileView, Vector2)>();
        private readonly Action<RunFileView> _release;
        private readonly Action<Vector2, double, int> _spit;
        private Vector2 _position;
        private float _elapsed;
        private float _closed;
        private int _count;
        private int _arrived;

        /// <param name="release">다 삼킨 파일의 그림을 돌려준다.</param>
        /// <param name="spit">휴지통이 닫히는 순간. 위치, 모은 용량, 삼킨 파일 수를 넘긴다.</param>
        public RecycleBinView(Transform layer, GameSounds sounds, Action<RunFileView> release, Action<Vector2, double, int> spit)
        {
            _sounds = sounds;
            _release = release;
            _spit = spit;
            _root = RetroUi.Rect(layer, "RecycleBin", 0, 0, 0, 0);
            for (var i = 0; i < SwirlCount; i++)
            {
                var dot = RetroUi.Image(_root, "Swirl", null, 0, 0, 10, 10);
                dot.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                dot.color = i % 3 == 0 ? Color.white : (Color)new Color32(150, 230, 255, 255);
                _swirl.Add(dot);
            }

            _icon = RetroUi.Image(_root, "Bin", "bin_open", 0, 0, Size, Size);
            _icon.rectTransform.pivot = new Vector2(0.5f, 0.5f);
            _root.gameObject.SetActive(false);
        }

        /// <summary>아직 뱉지 않은 용량. 표시할 숫자에서 뺀다.</summary>
        public double PendingReward { get; private set; }

        public void Open(Vector2 position)
        {
            if (_root.gameObject.activeSelf && _closed <= 0) Close();
            _position = position;
            _elapsed = 0;
            _closed = 0;
            _count = 0;
            _arrived = 0;
            _root.anchoredPosition = position;
            _root.localScale = Vector3.zero;
            _icon.sprite = Art.Get("bin_open");
            _root.gameObject.SetActive(true);
        }

        public void Swallow(RunFileView view, double reward)
        {
            PendingReward += reward;
            _count++;
            _files.Add((view, view.Position));
        }

        public void Update(float deltaTime)
        {
            if (!_root.gameObject.activeSelf) return;

            _elapsed += deltaTime;
            if (_closed > 0 || _elapsed >= PopSeconds + SuckSeconds + _files.Count * SuckDelay)
            {
                if (_closed <= 0) Close();
                _closed += deltaTime;
                var leave = Mathf.Clamp01(_closed / LeaveSeconds);
                // 꿀꺽 삼키듯 납작해졌다가 작아지며 사라진다
                var squash = Mathf.Sin(Mathf.Clamp01(leave * 2) * Mathf.PI) * 0.35f;
                var scale = Mathf.Clamp01((1 - leave) * 3);
                _root.localScale = new Vector3((1 + squash) * scale, (1 - squash) * scale, 1);
                if (leave >= 1) _root.gameObject.SetActive(false);
                return;
            }

            _root.localScale = Vector3.one * RetroUi.EaseOutBack(_elapsed / PopSeconds);
            _icon.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(_elapsed * 45) * 5);
            for (var i = 0; i < _swirl.Count; i++)
            {
                var time = Mathf.Repeat(_elapsed * 1.8f + (float)i / _swirl.Count, 1);
                var angle = i * 2.4f + time * 5;
                _swirl[i].rectTransform.anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (190 * (1 - time));
                _swirl[i].rectTransform.localScale = Vector3.one * (1.2f - time * 0.7f);
            }

            for (var i = 0; i < _files.Count; i++)
            {
                var progress = Mathf.Clamp01((_elapsed - i * SuckDelay) / (PopSeconds + SuckSeconds));
                _files[i].View.Suck(_files[i].From, _position, progress);
                if (progress < 1 || i < _arrived) continue;

                _arrived = i + 1;
                _sounds.Play(Sound.Swallow, GameSounds.Semitones(Mathf.Min(i, MaxSemitones))); // 삼킬수록 음이 올라간다
            }
        }

        private void Close()
        {
            foreach (var (view, _) in _files) _release(view);
            _files.Clear();
            foreach (var dot in _swirl) dot.rectTransform.localScale = Vector3.zero;
            _icon.sprite = Art.Get("bin_full");
            _icon.rectTransform.localRotation = Quaternion.identity;
            var reward = PendingReward;
            PendingReward = 0;
            _spit(_position, reward, _count);
        }
    }
}
