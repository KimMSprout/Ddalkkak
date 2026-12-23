using System;
using System.Collections.Generic;
using Game.Application;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Presentation
{
    public sealed class ProgramWindow
    {
        private const float RowHeight = 112;

        private readonly RectTransform _content;
        private readonly GameSession _session;
        private readonly List<(ProgramData Data, Button Button, TextMeshProUGUI Status)> _rows =
            new List<(ProgramData, Button, TextMeshProUGUI)>();

        public ProgramWindow(RectTransform content, GameSession session, Action<string> install)
        {
            _content = content;
            _session = session;

            for (var i = 0; i < session.Data.Programs.Count; i++)
            {
                var program = session.Data.Programs[i];
                var row = RetroUi.Panel(content, program.id, "panel_sunken", 8, 10 + i * (RowHeight + 6), 778, RowHeight);
                RetroUi.Image(row.transform, "Icon", "lobby_programs", 22, 28, 56, 56);
                RetroUi.Label(row.transform, program.displayName, 20, 100, 18, 400, 28, bold: true);
                RetroUi.Label(row.transform, program.description, 15, 100, 50, 460, 46, TextAlignmentOptions.TopLeft);
                var status = RetroUi.Label(row.transform, "", 16, 570, 16, 190, 28, TextAlignmentOptions.Center);
                var button = RetroUi.Button(row.transform, "설치", 595, 54, 140, 38, () => install(program.id));
                _rows.Add((program, button, status));
            }
        }

        public void SetVisible(bool visible) => _content.parent.gameObject.SetActive(visible);

        public void Refresh()
        {
            var next = _session.Progress.NextProgram(_session.Data);
            foreach (var (program, button, status) in _rows)
            {
                var installed = _session.Progress.HasProgram(program.id);
                status.text = installed ? "설치됨" : RetroUi.Megabytes(program.cost);
                button.gameObject.SetActive(!installed);
                RetroUi.SetEnabled(button, program == next && _session.Progress.Storage >= program.cost);
            }
        }
    }
}
