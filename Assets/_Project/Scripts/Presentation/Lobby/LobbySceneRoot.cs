using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>바탕화면 로비. 왼쪽 아이콘, 가운데 창 하나, 오른쪽 다음 목표, 아래 작업 표시줄.</summary>
    public sealed class LobbySceneRoot : SceneRoot
    {
        private const float WindowX = 140;
        private const float WindowY = 12;
        private const float WindowWidth = 810;
        private const float WindowHeight = 656;

        private GameSession _session;
        private RectTransform _stage;
        private SkillTreeWindow _skillTree;
        private ProgramWindow _programs;
        private GoalWindow _goal;
        private TextMeshProUGUI _start;
        private TextMeshProUGUI _record;
        private TextMeshProUGUI _storage;
        private readonly List<(FolderData Data, Image Icon, GameObject Lock)> _folders = new List<(FolderData, Image, GameObject)>();
        private bool _isBusy;
        private bool _isLeaving;

        public override void Initialize(AppServices services)
        {
            _session = services.Session;
            _stage = RetroUi.CreateStage(transform);

            CreateIcon("lobby_control_panel", "제어판\n(스킬트리)", 0, ShowSkillTree);
            CreateIcon("lobby_programs", "프로그램 설치", 1, ShowPrograms);
            for (var i = 0; i < _session.Data.Folders.Count; i++) CreateFolder(_session.Data.Folders[i], i + 2);

            _goal = new GoalWindow(_stage, _session, InstallProgram);
            _skillTree = new SkillTreeWindow(CreateWindow("제어판 - 스킬트리"), _session, BuySkill);
            _programs = new ProgramWindow(CreateWindow("프로그램 설치"), _session, InstallProgram);
            CreateTaskbar();

            Refresh();
            CloseWindows();
            // 판을 마치고 돌아오면 바로 강화할 수 있게 연다
            if (_session.HasFinishedRun) ShowSkillTree();
            if (_session.HasUnsavedRuns) RequestAsync(_session.RefreshAsync).Forget();
        }

        private void Update()
        {
            if (_session != null && Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) StartRun();
        }

        private RectTransform CreateWindow(string title) =>
            RetroUi.Window(_stage, title, WindowX, WindowY, WindowWidth, WindowHeight, CloseWindows);

        private Image CreateIcon(string sprite, string label, int row, Action onClick)
        {
            var area = RetroUi.Image(_stage, "Icon_" + label, null, 10, 14 + row * 112, 120, 104);
            area.color = Color.clear;
            area.raycastTarget = true;
            var button = area.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => onClick());

            var icon = RetroUi.Image(area.transform, "Icon", sprite, 32, 4, 56, 56);
            RetroUi.Label(area.transform, label, 14, 0, 62, 120, 38, TextAlignmentOptions.Top).color = Color.white;
            return icon;
        }

        private void CreateFolder(FolderData folder, int row)
        {
            var icon = CreateIcon("folder_" + folder.id, folder.displayName, row, () => OpenFolder(folder));
            var padlock = RetroUi.Image(icon.transform, "Lock", "icon_lock", 30, 28, 30, 30);
            _folders.Add((folder, icon, padlock.gameObject));
        }

        private void CreateTaskbar()
        {
            var bar = RetroUi.Panel(_stage, "Taskbar", "panel_raised", 0, RetroUi.StageHeight - RetroUi.TaskbarHeight,
                RetroUi.StageWidth, RetroUi.TaskbarHeight);
            var start = RetroUi.Button(bar.transform, "", 4, 4, 330, 32, StartRun);
            _start = RetroUi.Label(start.transform, "", 16, 0, 0, 330, 32, TextAlignmentOptions.Center);
            _record = RetroUi.Label(bar.transform, "", 15, 760, 0, 250, 40, TextAlignmentOptions.Right);
            var tray = RetroUi.Panel(bar.transform, "Storage", "panel_sunken", 1030, 5, 244, 30);
            _storage = RetroUi.Label(tray.transform, "", 17, 8, 0, 226, 30, TextAlignmentOptions.Right, true);
        }

        private void Refresh()
        {
            _start.text = $"▶ {_session.Data.Folder(_session.SelectedFolderId).displayName} 폴더 정리 시작 [Space]";
            _record.text = _session.HasUnsavedRuns
                ? "판 결과 저장 대기 중"
                : "최고 기록 " + RetroUi.Megabytes(_session.Profile.BestReward);
            _storage.text = "보유 " + RetroUi.Megabytes(_session.Progress.Storage);
            foreach (var (data, icon, padlock) in _folders)
            {
                var unlocked = _session.Progress.IsUnlocked(data.requiredProgram);
                icon.color = unlocked ? Color.white : new Color(1, 1, 1, 0.5f);
                padlock.SetActive(!unlocked);
            }

            _goal.Refresh();
            _skillTree.Refresh();
            _programs.Refresh();
        }

        private void CloseWindows()
        {
            _skillTree.SetVisible(false);
            _programs.SetVisible(false);
        }

        private void ShowSkillTree()
        {
            CloseWindows();
            _skillTree.SetVisible(true);
        }

        private void ShowPrograms()
        {
            CloseWindows();
            _programs.SetVisible(true);
        }

        private void OpenFolder(FolderData folder)
        {
            if (_session.TrySelectFolder(folder.id)) StartRun();
            else ShowPrograms();
        }

        private void StartRun()
        {
            if (_isBusy || _isLeaving) return;
            _isLeaving = true;
            SceneManager.LoadScene(SceneNames.Run);
        }

        private void BuySkill(string id) => RequestAsync(ct => _session.BuySkillAsync(id, ct)).Forget();

        private void InstallProgram(string id) => InstallAsync(id).Forget();

        private async UniTaskVoid InstallAsync(string id)
        {
            var installed = await RequestAsync(ct => _session.InstallProgramAsync(id, ct));
            if (installed && _session.HasReachedEnding) ShowEnding();
        }

        // 응답 순서가 바뀌어 옛 상태가 남지 않도록 한 번에 하나만 보낸다
        private async UniTask<bool> RequestAsync(Func<CancellationToken, UniTask<bool>> request)
        {
            if (_isBusy) return false;

            _isBusy = true;
            var succeeded = await request(destroyCancellationToken);
            _isBusy = false;
            Refresh();
            return succeeded;
        }

        // 연출은 그래픽 단계에서 다듬는다
        private void ShowEnding()
        {
            RectTransform content = null;
            content = RetroUi.Window(_stage, "OS 업그레이드", 390, 220, 500, 240, () => Destroy(content.parent.gameObject));
            RetroUi.Label(content, "업그레이드 완료!", 32, 0, 24, 484, 50, TextAlignmentOptions.Center, true);
            RetroUi.Label(content, "PC가 새것처럼 깨끗해졌습니다.\n계속 정리하며 최고 기록에 도전할 수 있습니다.", 16, 0, 80, 484, 60, TextAlignmentOptions.Center);
            RetroUi.Button(content, "확인", 182, 150, 120, 36, () => Destroy(content.parent.gameObject));
        }
    }
}
