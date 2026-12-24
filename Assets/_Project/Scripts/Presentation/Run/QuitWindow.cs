using System;
using TMPro;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>판을 도중에 끝낼지 묻는 창. 열려 있는 동안 판은 멈춘다.</summary>
    public sealed class QuitWindow
    {
        private readonly GameObject _dim;
        private readonly GameObject _window;

        public QuitWindow(Transform stage, Action onQuit, Action onCancel)
        {
            var dim = RetroUi.Image(stage, "Dim", null, 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            dim.color = new Color(0, 0, 0, 0.4f);
            dim.raycastTarget = true; // 뒤의 종료 버튼이 눌리지 않게 막는다
            _dim = dim.gameObject;

            var content = RetroUi.Window(stage, "정리 종료", 440, 260, 400, 190, onCancel);
            _window = content.parent.gameObject;
            RetroUi.Label(content, "지금 정리를 끝낼까요?", 20, 0, 16, 384, 30, TextAlignmentOptions.Center, true);
            RetroUi.Label(content, "지금까지 확보한 용량은 받을 수 있습니다.", 15, 0, 50, 384, 26, TextAlignmentOptions.Center);
            RetroUi.Button(content, "종료하기", 32, 96, 150, 36, onQuit);
            RetroUi.Button(content, "계속하기 [Esc]", 202, 96, 150, 36, onCancel);
            SetVisible(false);
        }

        public bool IsOpen => _window.activeSelf;

        public void SetVisible(bool isVisible)
        {
            _dim.SetActive(isVisible);
            _window.SetActive(isVisible);
        }
    }
}
