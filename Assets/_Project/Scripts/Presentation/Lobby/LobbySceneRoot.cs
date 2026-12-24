using System;
using System.Collections.Generic;
using System.Linq;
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
        private const float UnlockSeconds = 0.45f;
        private const float SpendSeconds = 0.4f;

        private GameSession _session;
        private GameSounds _sounds;
        private MuteButton _mute;
        private RunEffects _effects;
        private InstallWindow _installWindow;
        private EndingScreen _ending; // 엔딩이 나오는 동안에만 있다
        private RectTransform _stage;
        private SkillTreeWindow _skillTree;
        private ProgramWindow _programs;
        private GoalWindow _goal;
        private TextMeshProUGUI _start;
        private TextMeshProUGUI _record;
        private TextMeshProUGUI _storage;
        private readonly List<(FolderData Data, Image Icon, GameObject Lock)> _folders = new List<(FolderData, Image, GameObject)>();
        private double _shownStorage;
        private float _spend;
        private RectTransform _unlockedIcon;
        private float _unlock;
        private bool _isBusy;
        private bool _isLeaving;

        public override void Initialize(AppServices services, GameSounds sounds)
        {
            _session = services.Session;
            _sounds = sounds;
            _sounds.PlayMusic(Music.Main);
            _stage = RetroUi.CreateStage(transform);

            CreateIcon("lobby_control_panel", "제어판\n(스킬트리)", 0, ShowSkillTree);
            CreateIcon("lobby_programs", "프로그램 설치", 1, ShowPrograms);
            for (var i = 0; i < _session.Data.Folders.Count; i++) CreateFolder(_session.Data.Folders[i], i + 2);

            _goal = new GoalWindow(_stage, _session, InstallProgram);
            _skillTree = new SkillTreeWindow(CreateWindow("제어판 - 스킬트리"), _session, sounds, BuySkill);
            _programs = new ProgramWindow(CreateWindow("프로그램 설치"), _session, InstallProgram);
            CreateTaskbar();
            _effects = new RunEffects(RetroUi.Rect(_stage, "Effects", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight));
            _installWindow = new InstallWindow(_stage);

            _shownStorage = _session.Progress.Storage;
            Refresh();
            CloseWindows();
            // 판을 마치고 돌아오면 바로 강화할 수 있게 연다
            if (_session.HasFinishedRun) ShowSkillTree();
            if (_session.HasUnsavedRuns) RequestAsync(_session.RefreshAsync).Forget();
        }

        private void Update()
        {
            if (_session == null) return;

            _mute.Update();
            _effects.Update(Time.deltaTime);
            _skillTree.Animate(Time.deltaTime);
            _installWindow.Animate(Time.deltaTime);
            _ending?.Animate(Time.deltaTime);
            AnimateStorage(Time.deltaTime);
            AnimateUnlock(Time.deltaTime);
            if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) StartRun();
        }

        /// <summary>표시 숫자가 실제 용량을 따라간다. 용량을 쓰면 잠깐 붉어진다.</summary>
        private void AnimateStorage(float deltaTime)
        {
            var storage = _session.Progress.Storage;
            _shownStorage += (storage - _shownStorage) * (1 - Mathf.Exp(-9 * deltaTime));
            if (Math.Abs(storage - _shownStorage) < 0.5) _shownStorage = storage;
            _spend = Mathf.Max(0, _spend - deltaTime);
            _storage.text = "보유 " + RetroUi.Megabytes((long)Math.Round(_shownStorage));
            _storage.color = Color.Lerp(RetroUi.TextColor, RetroUi.AlertColor, _spend / SpendSeconds);
        }

        private void AnimateUnlock(float deltaTime)
        {
            if (_unlock <= 0) return;
            _unlock = Mathf.Max(0, _unlock - deltaTime);
            _unlockedIcon.localScale = Vector3.one * (1 + 0.8f * _unlock / UnlockSeconds);
        }

        private RectTransform CreateWindow(string title) =>
            RetroUi.Window(_stage, title, WindowX, WindowY, WindowWidth, WindowHeight, DismissWindow);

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
            RetroUi.CenterPivot(icon.rectTransform);
        }

        private void CreateTaskbar()
        {
            var bar = RetroUi.Panel(_stage, "Taskbar", "panel_raised", 0, RetroUi.StageHeight - RetroUi.TaskbarHeight,
                RetroUi.StageWidth, RetroUi.TaskbarHeight);
            var start = RetroUi.Button(bar.transform, "", 4, 4, 330, 32, StartRun);
            _start = RetroUi.Label(start.transform, "", 16, 0, 0, 330, 32, TextAlignmentOptions.Center);
            _mute = new MuteButton(bar.transform, 342, 4, _sounds);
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

        private void DismissWindow()
        {
            CloseWindows();
            _sounds.Play(Sound.WindowClose);
        }

        private void ShowSkillTree()
        {
            CloseWindows();
            _skillTree.SetVisible(true);
            _sounds.Play(Sound.WindowOpen);
        }

        private void ShowPrograms()
        {
            CloseWindows();
            _programs.SetVisible(true);
            _sounds.Play(Sound.WindowOpen);
        }

        private void OpenFolder(FolderData folder)
        {
            if (_session.TrySelectFolder(folder.id))
            {
                StartRun();
                return;
            }

            _sounds.Play(Sound.Denied);
            ShowPrograms();
        }

        private void StartRun()
        {
            if (_isBusy || _isLeaving || _ending != null) return;
            _isLeaving = true;
            SceneManager.LoadScene(SceneNames.Run);
        }

        private void BuySkill(string id) => BuySkillAsync(id).Forget();

        private async UniTaskVoid BuySkillAsync(string id)
        {
            if (_isBusy) return;

            // 성공한 소리는 스킬트리가 연출과 함께 낸다
            if (!await RequestAsync(ct => _session.BuySkillAsync(id, ct))) _sounds.Play(Sound.Denied);
        }

        private void InstallProgram(string id) => InstallAsync(id).Forget();

        private async UniTaskVoid InstallAsync(string id)
        {
            if (_isBusy) return;

            _isBusy = true;
            _installWindow.Show(_session.Data.Programs.First(program => program.id == id).displayName);
            _sounds.Play(Sound.Install);
            // 서버의 답이 빨라도 진행 막대가 다 찰 때까지는 보여 준다
            var storage = _session.Progress.Storage;
            var request = _session.InstallProgramAsync(id, destroyCancellationToken);
            await UniTask.Delay(TimeSpan.FromSeconds(InstallWindow.FillSeconds), cancellationToken: destroyCancellationToken);
            var installed = await request;
            _isBusy = false;
            _installWindow.Hide();

            var locked = _folders.Where(folder => folder.Lock.activeSelf).ToArray();
            ShowSpending(storage);
            Refresh();
            _sounds.Play(installed ? Sound.Installed : Sound.Denied);
            foreach (var folder in locked)
            {
                if (!folder.Lock.activeSelf) ShowUnlocked(folder.Icon.rectTransform);
            }

            if (installed && _session.HasReachedEnding) ShowEnding();
        }

        /// <summary>자물쇠가 부서지고 폴더가 튀어 오른다.</summary>
        private void ShowUnlocked(RectTransform icon)
        {
            Vector2 position = _stage.InverseTransformPoint(icon.position);
            position += new Vector2(RetroUi.StageWidth, -RetroUi.StageHeight) / 2; // 무대의 왼쪽 위에서 잰 위치로 바꾼다
            _effects.ShatterIcon(Art.Get("icon_lock"), position + new Vector2(18, -16), new Vector2(36, 36), Color.white);
            _effects.Burst(position, 30, new Color32(255, 214, 70, 255));
            _effects.ShowText("폴더 열림!", position + new Vector2(70, 30), 24, new Color32(255, 225, 90, 255), 2);
            _unlockedIcon = icon;
            _unlock = UnlockSeconds;
            _sounds.Play(Sound.Padlock);
        }

        private void ShowSpending(long storageBefore)
        {
            var spent = storageBefore - _session.Progress.Storage;
            if (spent <= 0) return;
            _spend = SpendSeconds;
            _effects.ShowText("-" + RetroUi.Megabytes(spent), new Vector2(1160, -650), 24, new Color32(255, 110, 90, 255), 1.6f);
        }

        // 응답 순서가 바뀌어 옛 상태가 남지 않도록 한 번에 하나만 보낸다
        private async UniTask<bool> RequestAsync(Func<CancellationToken, UniTask<bool>> request)
        {
            if (_isBusy) return false;

            _isBusy = true;
            var storage = _session.Progress.Storage;
            var succeeded = await request(destroyCancellationToken);
            _isBusy = false;
            ShowSpending(storage);
            Refresh();
            return succeeded;
        }

        private void ShowEnding() => _ending = new EndingScreen(_stage, _session, _sounds, CloseEnding);

        private void CloseEnding()
        {
            _ending.Close();
            _ending = null;
        }
    }
}
