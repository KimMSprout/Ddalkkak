using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>효과음과 배경음악을 낸다. 씬이 바뀌어도 소리가 끊기지 않게 Bootstrap과 함께 살아 있다.</summary>
    public sealed class GameSounds : MonoBehaviour
    {
        private const string MutedKey = "sound_muted";
        private const int VoiceCount = 20;
        private const float MinInterval = 0.05f; // 같은 소리가 한꺼번에 겹쳐 커지지 않게 한다
        private const float ChainSeconds = 0.7f;
        private const float MasterVolume = 0.4f; // 스킬이 한꺼번에 터져도 소리가 찢어지지 않는 크기
        private const float MusicVolume = 0.3f; // 효과음을 가리지 않는 크기

        // 이어서 부술 때마다 올라가는 음. 5음계라 어떤 순서로 겹쳐도 어울린다
        private static readonly int[] ChainSemitones = { 0, 2, 4, 7, 9, 12, 14, 16 };

        private readonly Dictionary<Sound, AudioClip> _clips = new Dictionary<Sound, AudioClip>();
        private readonly Dictionary<Music, AudioClip> _tracks = new Dictionary<Music, AudioClip>();
        private readonly Dictionary<Sound, float> _playedAt = new Dictionary<Sound, float>();
        private readonly List<AudioSource> _voices = new List<AudioSource>();
        private AudioSource _music;
        private Button _hovered;
        private int _nextVoice;
        private int _chain;
        private float _brokenAt = float.MinValue;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                var clip = Resources.Load<AudioClip>("Audio/" + sound);
                if (clip == null) Debug.LogError($"소리가 없습니다: Resources/Audio/{sound}");
                else _clips.Add(sound, clip);
            }

            foreach (Music music in Enum.GetValues(typeof(Music)))
            {
                var clip = Resources.Load<AudioClip>("Audio/Music" + music);
                if (clip == null) Debug.LogError($"배경음악이 없습니다: Resources/Audio/Music{music}");
                else _tracks.Add(music, clip);
            }

            for (var i = 0; i < VoiceCount; i++)
            {
                var voice = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                _voices.Add(voice);
            }

            _music = gameObject.AddComponent<AudioSource>();
            _music.playOnAwake = false;
            _music.loop = true;
            _music.volume = MusicVolume;
            _music.priority = 0; // 효과음이 몰려도 음악이 끊기지 않게 한다

            SetMuted(PlayerPrefs.GetInt(MutedKey, 0) == 1);
        }

        private void Update()
        {
            if (Pointer.current == null || EventSystem.current == null) return;
            if (!(EventSystem.current.currentInputModule is InputSystemUIInputModule module)) return;

            // 화면마다 버튼에 소리를 달지 않도록 커서 아래의 버튼을 여기서 한 번에 찾는다
            var target = module.GetLastRaycastResult(Pointer.current.deviceId).gameObject;
            var button = target == null ? null : target.GetComponentInParent<Button>();
            if (button != null && button != _hovered) Play(Sound.Hover);
            _hovered = button;
            if (button != null && Pointer.current.press.wasPressedThisFrame) Play(button.interactable ? Sound.Button : Sound.Denied);
        }

        public void ToggleMuted()
        {
            SetMuted(!IsMuted);
            PlayerPrefs.SetInt(MutedKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            Play(Sound.Button); // 다시 켰을 때 소리가 나는지 바로 알 수 있게 한다
        }

        /// <summary>배경음악을 바꾼다. 이미 나오는 곡이면 끊지 않고 이어 간다.</summary>
        public void PlayMusic(Music music)
        {
            if (!_tracks.TryGetValue(music, out var clip) || _music.clip == clip) return;
            _music.clip = clip;
            if (!IsMuted) _music.Play();
        }

        public void Play(Sound sound, float pitch = 1, float volume = 1)
        {
            if (IsMuted || !_clips.TryGetValue(sound, out var clip)) return;
            if (_playedAt.TryGetValue(sound, out var playedAt) && Time.unscaledTime - playedAt < MinInterval) return;

            _playedAt[sound] = Time.unscaledTime;
            var voice = _voices[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _voices.Count;
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = volume * MasterVolume;
            voice.Play();
        }

        /// <summary>파일이 부서지는 소리. 이어서 부수면 음이 점점 올라간다.</summary>
        public void PlayBreak(bool isBig)
        {
            _chain = Time.unscaledTime - _brokenAt < ChainSeconds ? _chain + 1 : 0;
            _brokenAt = Time.unscaledTime;
            if (isBig) Play(Sound.BigBreak);
            Play(Sound.Break, Semitones(ChainSemitones[Mathf.Min(_chain, ChainSemitones.Length - 1)]));
        }

        public static float Semitones(int count) => Mathf.Pow(2, count / 12f);

        private void SetMuted(bool muted)
        {
            IsMuted = muted;
            if (!muted)
            {
                if (_music.clip != null) _music.Play();
                return;
            }

            _music.Pause(); // 다시 켜면 멈춘 곳부터 이어진다
            foreach (var voice in _voices) voice.Stop();
        }
    }
}
