using System;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    public sealed class ResultWindow
    {
        private readonly TextMeshProUGUI _status;
        private readonly Button _button;

        public ResultWindow(Transform stage, RunResult result, bool isNewRecord, Action onContinue)
        {
            var content = RetroUi.Window(stage, "정리 완료", 420, 180, 440, 330);
            RetroUi.Label(content, "확보한 용량", 16, 0, 12, 424, 24, TextAlignmentOptions.Center);
            RetroUi.Label(content, RetroUi.Megabytes(result.Reward), 40, 0, 38, 424, 54, TextAlignmentOptions.Center, true);
            RetroUi.Label(content, isNewRecord ? "★ 최고 기록 갱신 ★" : "", 18, 0, 94, 424, 28, TextAlignmentOptions.Center, true)
                .color = RetroUi.AlertColor;
            RetroUi.Label(content, $"부순 파일  {result.DestroyedFiles}개\n도달 레벨  {result.Level}\n정리 시간  {result.Seconds:F0}초", 16,
                0, 130, 424, 78, TextAlignmentOptions.Center);
            _status = RetroUi.Label(content, "", 13, 0, 212, 424, 22, TextAlignmentOptions.Center);
            _button = RetroUi.Button(content, "", 112, 240, 200, 38, onContinue);
            RetroUi.Label(_button.transform, "강화하러 가기 [Space]", 16, 0, 0, 200, 38, TextAlignmentOptions.Center);
            ShowSaving();
        }

        public void ShowSaving() => Show("저장하는 중...", RetroUi.MutedColor, false);
        public void ShowSaved() => Show("저장했습니다", RetroUi.MutedColor, true);
        public void ShowQueued() => Show("연결이 끊겼습니다. 다시 연결되면 자동으로 저장합니다.", RetroUi.AlertColor, true);
        public void ShowRejected() => Show("서버가 이 판의 결과를 받아들이지 않았습니다.", RetroUi.AlertColor, true);

        private void Show(string status, Color color, bool enabled)
        {
            _status.text = status;
            _status.color = color;
            RetroUi.SetEnabled(_button, enabled);
        }
    }
}
