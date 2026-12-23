using System;
using Game.Application;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>다음에 설치할 프로그램을 고지서처럼 항상 보여준다.</summary>
    public sealed class GoalWindow
    {
        private readonly GameSession _session;
        private readonly TextMeshProUGUI _name;
        private readonly TextMeshProUGUI _cost;
        private readonly TextMeshProUGUI _remaining;
        private readonly ProgressBar _bar;
        private readonly Button _install;

        public GoalWindow(Transform stage, GameSession session, Action<string> install)
        {
            _session = session;
            var content = RetroUi.Window(stage, "다음 설치", 962, 12, 306, 270);
            _name = RetroUi.Label(content, "", 22, 0, 10, 290, 32, TextAlignmentOptions.Center, true);
            RetroUi.Label(content, "필요한 용량", 14, 0, 50, 290, 20, TextAlignmentOptions.Center).color = RetroUi.AlertColor;
            _cost = RetroUi.Label(content, "", 30, 0, 72, 290, 40, TextAlignmentOptions.Center, true);
            _bar = new ProgressBar(content, 16, 120, 258, 24, RetroUi.TitleColor);
            _remaining = RetroUi.Label(content, "", 14, 0, 148, 290, 22, TextAlignmentOptions.Center);
            _install = RetroUi.Button(content, "설치", 75, 178, 140, 38, () => install(_session.Progress.NextProgram(_session.Data).id));
        }

        public void Refresh()
        {
            var program = _session.Progress.NextProgram(_session.Data);
            _install.gameObject.SetActive(program != null);
            if (program == null)
            {
                _name.text = "모두 설치했습니다";
                _cost.text = "완료";
                _remaining.text = "";
                _bar.Set(1);
                return;
            }

            var storage = _session.Progress.Storage;
            _name.text = program.displayName;
            _cost.text = RetroUi.Megabytes(program.cost);
            _bar.Set((double)storage / program.cost);
            _remaining.text = storage >= program.cost ? "지금 설치할 수 있습니다" : $"{RetroUi.Megabytes(program.cost - storage)} 더 필요";
            RetroUi.SetEnabled(_install, storage >= program.cost);
        }
    }
}
