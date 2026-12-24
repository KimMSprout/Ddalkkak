using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Game.Presentation
{
    /// <summary>소리를 켜고 끄는 버튼. M 키로도 바꾼다.</summary>
    public sealed class MuteButton
    {
        private readonly GameSounds _sounds;
        private readonly TextMeshProUGUI _label;

        public MuteButton(Transform parent, float x, float y, GameSounds sounds)
        {
            _sounds = sounds;
            var button = RetroUi.Button(parent, "", x, y, 104, 32, Toggle);
            _label = RetroUi.Label(button.transform, "", 15, 0, 0, 104, 32, TextAlignmentOptions.Center);
            Refresh();
        }

        public void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame) Toggle();
        }

        private void Toggle()
        {
            _sounds.ToggleMuted();
            Refresh();
        }

        private void Refresh()
        {
            _label.text = _sounds.IsMuted ? "소리 끔 [M]" : "소리 켬 [M]";
            _label.color = _sounds.IsMuted ? RetroUi.MutedColor : RetroUi.TextColor;
        }
    }
}
