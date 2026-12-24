using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;

namespace Game.Presentation
{
    /// <summary>판 화면. 입력을 시뮬레이션에 넣고 결과를 그리기만 한다.</summary>
    public sealed class RunSceneRoot : SceneRoot
    {
        private const float CellSize = 78;
        private const float BoardX = 16;
        private const float BoardY = 50;
        private const float HudBottom = 44;
        private const float AugmentDelaySeconds = 0.4f; // 레벨업 연출을 보여 준 뒤에 창을 연다
        private const float MaxFrameSeconds = 0.1f; // 탭을 벗어났다 와도 시간이 한꺼번에 흐르지 않게 한다

        private static readonly Color RewardColor = new Color32(255, 225, 90, 255);
        private static readonly Color CriticalColor = new Color32(255, 90, 60, 255);
        private static readonly Color AutoColor = new Color32(190, 215, 225, 255);
        private static readonly Color TimeColor = new Color32(130, 255, 150, 255);

        private readonly Dictionary<int, RunFileView> _views = new Dictionary<int, RunFileView>();
        private readonly List<RunFileView> _dying = new List<RunFileView>();
        private readonly Stack<RunFileView> _pool = new Stack<RunFileView>();
        private readonly List<RectTransform> _helpers = new List<RectTransform>();

        private GameSession _session;
        private GameSounds _sounds;
        private RunSimulation _run;
        private RectTransform _board;
        private RectTransform _iconLayer;
        private RectTransform _popupLayer;
        private RectTransform _cursorLayer;
        private RunCursor _cursor;
        private RunHud _hud;
        private readonly RunImpact _impact = new RunImpact();
        private RectTransform[] _shakenLayers;
        private RunEffects _effects;
        private StaticArcs _arcs;
        private RunDog _dog; // 강아지 스킬을 찍지 않았으면 null
        private BlueScreenView _blueScreen;
        private CardCascadeView _cards;
        private RecycleBinView _bin;
        private MineFieldView _mines;
        private DefragView _defrag;
        private RectTransform[] _skillLayers;
        private RewardChips _chips;
        private AugmentWindow _augmentWindow;
        private QuitWindow _quitWindow;
        private ResultWindow _resultWindow;
        private RunResult _result;
        private Camera _camera;
        private float _accumulator;
        private float _augmentDelay;
        private bool _clickPending;
        private bool _isSaving;
        private int _cardCount;
        private int _mineCount;
        private bool _wasDefragmenting;

        public override void Initialize(AppServices services, GameSounds sounds)
        {
            _session = services.Session;
            _sounds = sounds;
            _run = _session.StartRun();
            _camera = Camera.main;

            var stage = RetroUi.CreateStage(transform);
            var config = _session.Data.Config;
            _board = RetroUi.Rect(stage, "Board", BoardX, BoardY, config.gridWidth * CellSize, config.gridHeight * CellSize);
            _iconLayer = CreateLayer("Icons");
            _popupLayer = CreateLayer("Popups");
            var defragLayer = CreateLayer("Defrag");
            var mineLayer = CreateLayer("Mines");
            if (_run.HasDog) _dog = new RunDog(CreateLayer("Dog"), ToBoard(_run.DogX, _run.DogY));
            var areaLayer = CreateLayer("DamageArea");
            var cardLayer = CreateLayer("Cards");
            var binLayer = CreateLayer("RecycleBin");
            var arcLayer = CreateLayer("StaticArcs");
            _arcs = new StaticArcs(arcLayer);
            var effectLayer = CreateLayer("Effects");
            _effects = new RunEffects(effectLayer);
            _cards = new CardCascadeView(cardLayer, ToBoard);
            _bin = new RecycleBinView(binLayer, sounds, Release, SpitReward);
            _mines = new MineFieldView(mineLayer, _effects, ToBoard);
            _defrag = new DefragView(defragLayer, (float)config.defragHeight * CellSize);
            _skillLayers = new[] { defragLayer, mineLayer, cardLayer };
            _shakenLayers = new[] { _iconLayer, _popupLayer, arcLayer, effectLayer }; // 커서와 범위 원은 조준에 쓰므로 흔들지 않는다
            _cursorLayer = CreateLayer("Cursors");
            _cursor = new RunCursor(areaLayer, _cursorLayer);

            _hud = new RunHud(stage, _board, _session.Data.Folder(_session.SelectedFolderId).displayName, _run.HasBlueScreen, sounds, OpenQuit);
            var chipLayer = RetroUi.Rect(stage, "Chips", 0, 0, RetroUi.StageWidth, RetroUi.StageHeight);
            _chips = new RewardChips(chipLayer, CollectReward);
            _blueScreen = new BlueScreenView(stage);
            _augmentWindow = new AugmentWindow(stage, ChooseAugment);
            _quitWindow = new QuitWindow(stage, Quit, CloseQuit);
            ShowEvents();
            Render(_run.CursorX, _run.CursorY);
            _sounds.Play(Sound.RunStart);
            _sounds.PlayMusic(Music.Folder);
            Cursor.visible = false;
        }

        private void OnDestroy() => Cursor.visible = true;

        private void Update()
        {
            if (_run == null) return;

            _impact.Update(Time.deltaTime);
            foreach (var layer in _shakenLayers) layer.anchoredPosition = _impact.Offset;

            _cursor.Animate(Time.deltaTime);
            _blueScreen.Update(Time.deltaTime); // 게임이 멈춘 동안에도 움직인다
            if (!_impact.IsStopped)
            {
                _effects.Update(Time.deltaTime);
                _arcs.Update(Time.deltaTime);
                _dog?.Update(Time.deltaTime, ToBoard(_run.DogX, _run.DogY));
                _cards.Update(_run.Cards, Time.deltaTime);
                _mines.Update(_run.Mines, Time.deltaTime);
                _defrag.Update(_run.IsDefragmenting, ToBoard(_run.DefragX, _run.DefragY), Time.deltaTime);
                _bin.Update(Time.deltaTime);
                foreach (var view in _views.Values) view.Animate(Time.deltaTime);
                AnimateDying();
                _chips.Update(Time.deltaTime, _hud.RewardPosition);
            }

            _hud.Animate(_run, System.Math.Max(0, _run.Reward - _chips.InFlight - _bin.PendingReward), Time.deltaTime);

            switch (_run.Phase)
            {
                case RunPhase.Playing:
                    if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) ToggleQuit();
                    if (!_quitWindow.IsOpen) Play();
                    break;
                case RunPhase.ChoosingAugment:
                    UpdateAugments();
                    break;
                case RunPhase.Finished:
                    _resultWindow.Animate(Time.deltaTime);
                    if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Continue();
                    break;
            }
        }

        private void Play()
        {
            var pointer = Pointer.current;
            var (x, y) = ReadCursor(pointer);
            // 위쪽 막대에서는 진짜 커서를 보여 주고, 종료 버튼을 누른 클릭이 파일을 때리지 않게 한다
            var isOverHud = IsOverHud(pointer);
            Cursor.visible = isOverHud;
            if (pointer != null && pointer.press.wasPressedThisFrame && !isOverHud) _clickPending = true;

            // 멈춘 동안 누른 클릭은 _clickPending에 남아 있다가 다시 움직일 때 들어간다
            if (!_impact.IsStopped) _accumulator += Mathf.Min(Time.deltaTime, MaxFrameSeconds);
            while (_accumulator >= RunSimulation.TickSeconds && _run.Phase == RunPhase.Playing && !_impact.IsStopped)
            {
                _accumulator -= (float)RunSimulation.TickSeconds;
                _run.Step(new RunInput(x, y, _clickPending));
                if (_clickPending)
                {
                    _cursor.Click(ToBoard(_run.CursorX, _run.CursorY));
                    _sounds.Play(Sound.Click);
                }

                _clickPending = false;
                ShowEvents();
            }

            Render(x, y);
            if (_run.Phase == RunPhase.ChoosingAugment) _augmentDelay = AugmentDelaySeconds;
            else if (_run.Phase == RunPhase.Finished) FinishRun("시간 종료!");
        }

        private bool IsOverHud(Pointer pointer) =>
            pointer != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _board, pointer.position.ReadValue(), _camera, out var local) && local.y > BoardY - HudBottom;

        private void ToggleQuit()
        {
            if (_quitWindow.IsOpen) CloseQuit();
            else OpenQuit();
        }

        private void OpenQuit()
        {
            if (_run.Phase != RunPhase.Playing) return;
            _clickPending = false;
            Cursor.visible = true;
            _quitWindow.SetVisible(true);
            _sounds.Play(Sound.WindowOpen);
        }

        private void CloseQuit()
        {
            _quitWindow.SetVisible(false);
            _sounds.Play(Sound.WindowClose);
        }

        private void Quit()
        {
            if (_run.Phase != RunPhase.Playing) return;
            CloseQuit();
            _run.Quit();
            FinishRun("정리 종료!");
        }

        private (double X, double Y) ReadCursor(Pointer pointer)
        {
            if (pointer == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _board, pointer.position.ReadValue(), _camera, out var local))
                return (_run.CursorX, _run.CursorY);

            var config = _session.Data.Config;
            return (Mathf.Clamp(local.x / CellSize, 0, config.gridWidth),
                Mathf.Clamp(config.gridHeight + local.y / CellSize, 0, config.gridHeight));
        }

        private void ShowEvents()
        {
            var arcStart = ToBoard(_run.CursorX, _run.CursorY);
            RunFile swallowed = null;
            foreach (var runEvent in _run.Events)
            {
                var file = runEvent.File;
                switch (runEvent.Type)
                {
                    case RunEventType.FileSpawned:
                        var view = _pool.Count > 0 ? _pool.Pop() : new RunFileView(_iconLayer);
                        view.Bind(file, file.Kind == FileKind.Popup ? _popupLayer : _iconLayer, ToBoard(file.X, file.Y), CellSize);
                        _views.Add(file.Id, view);
                        if (file.Kind == FileKind.Popup) _sounds.Play(Sound.Popup);
                        break;
                    case RunEventType.FileDamaged:
                        _views[file.Id].Refresh(file);
                        _views[file.Id].Punch(runEvent.IsClick);
                        ShowDamage(runEvent);
                        break;
                    case RunEventType.FileInfected:
                        _views[file.Id].Refresh(file);
                        _sounds.Play(Sound.Virus, Random.Range(0.9f, 1.1f), 0.6f);
                        break;
                    case RunEventType.FileDestroyed:
                        if (file == swallowed) Swallow(file, runEvent.Value);
                        else ShowDestroyed(file, runEvent.Value);
                        break;
                    case RunEventType.DogBit:
                        _dog?.Bite(ToBoard(file.X, file.Y));
                        _sounds.Play(Sound.Dog, Random.Range(0.9f, 1.15f), 0.7f);
                        break;
                    case RunEventType.StaticArced:
                        _arcs.Show(arcStart, ToBoard(file.X, file.Y));
                        arcStart = ToBoard(file.X, file.Y);
                        _sounds.Play(Sound.Zap, Random.Range(0.9f, 1.2f), 0.7f);
                        break;
                    case RunEventType.BlueScreen:
                        _blueScreen.Show((int)runEvent.Value);
                        _impact.Hit(18, BlueScreenView.HoldSeconds);
                        _sounds.Play(Sound.BlueScreen);
                        break;
                    case RunEventType.BinOpened:
                        _bin.Open(ToBoard(runEvent.X, runEvent.Y));
                        _sounds.Play(Sound.BinOpen);
                        break;
                    case RunEventType.BinSwallowed:
                        swallowed = file; // 바로 뒤에 이 파일이 부서졌다는 기록이 오면 휴지통으로 보낸다
                        break;
                    case RunEventType.MineExploded:
                        _mines.Explode(ToBoard(runEvent.X, runEvent.Y), (float)_session.Data.Config.mineRadius * CellSize, (int)runEvent.Value);
                        _impact.Hit(8, 0.03f);
                        _sounds.Play(Sound.Mine, Random.Range(0.9f, 1.15f), 0.8f);
                        break;
                    case RunEventType.LevelUp:
                        _hud.ShowLevelUp();
                        _sounds.Play(Sound.LevelUp);
                        _effects.ShowText("레벨 업!", ToBoard(_run.CursorX, _run.CursorY + 1.4), 36, RewardColor, 2.2f);
                        break;
                    case RunEventType.TimeExtended:
                        _effects.ShowText($"+{runEvent.Value:0.#}초", ToBoard(_run.CursorX, _run.CursorY + 0.8), 24, TimeColor);
                        _sounds.Play(Sound.Time);
                        break;
                }
            }

            // 카드, 지뢰, 조각 모음은 따로 기록이 없어서 새로 생겼는지로 안다
            if (_run.Cards.Count > _cardCount) _sounds.Play(Sound.Card, Random.Range(0.9f, 1.1f));
            if (_run.IsDefragmenting && !_wasDefragmenting) _sounds.Play(Sound.Defrag);
            if (_run.Mines.Count > _mineCount) _sounds.Play(Sound.MineArm);
            _cardCount = _run.Cards.Count;
            _mineCount = _run.Mines.Count;
            _wasDefragmenting = _run.IsDefragmenting;
        }

        private void CollectReward()
        {
            _hud.BumpReward();
            _sounds.Play(Sound.Coin, Random.Range(0.95f, 1.1f), 0.6f);
        }

        private void ShowDamage(RunEvent runEvent)
        {
            var file = runEvent.File;
            var position = ToBoard(file.X, file.Y) + Vector2.up * 30; // 아이콘과 용량 글자를 가리지 않게 위에 띄운다
            var text = runEvent.Value.ToString("0.#");
            if (runEvent.IsCritical)
            {
                _effects.ShowText(text + "!", position, 32, CriticalColor, 2.2f);
                _effects.Strike(ToBoard(file.X, file.Y), (float)file.Width * CellSize / 2, CriticalColor);
                _impact.Hit(5, 0.035f);
                _sounds.Play(Sound.Critical, Random.Range(0.95f, 1.1f));
            }
            else if (runEvent.IsClick) _effects.ShowText(text, position, 22, Color.white, 1.7f);
            else _effects.ShowText(text, position, 15, AutoColor, 1.2f);

            if (!runEvent.IsCritical) _sounds.Play(Sound.Hit, Random.Range(0.9f, 1.15f), runEvent.IsClick ? 1 : 0.35f);
        }

        private void ShowDestroyed(RunFile file, double reward)
        {
            _views.Remove(file.Id, out var view);
            view.Die();
            _dying.Add(view);

            var position = ToBoard(file.X, file.Y);
            var isBig = file.Width > 1;
            if (isBig) _impact.Hit(11, 0.06f);
            _sounds.PlayBreak(isBig);
            if (file.IsGolden) _sounds.Play(Sound.Golden);
            var isRich = isBig || file.IsGolden;
            _effects.Burst(position, isRich ? 16 : 5, RewardColor);
            if (reward <= 0) return;

            _chips.Launch(_board.anchoredPosition + position, reward, isRich ? 8 : 2);
            _effects.ShowText("+" + RetroUi.Megabytes((long)System.Math.Round(reward)), position + Vector2.down * (isBig ? 16 : 8), isRich ? 30 : 18, RewardColor, 1.2f);
        }

        private void Swallow(RunFile file, double reward)
        {
            _views.Remove(file.Id, out var view);
            view.Die();
            _bin.Swallow(view, reward);
        }

        private void Release(RunFileView view)
        {
            view.Hide();
            _pool.Push(view);
        }

        private void SpitReward(Vector2 position, double reward, int files)
        {
            if (files == 0) return; // 하나도 삼키지 못했다
            _impact.Hit(12, 0.05f);
            _sounds.Play(Sound.BinClose);
            _effects.Burst(position, 30, RewardColor);
            if (reward <= 0) return;

            _chips.Launch(_board.anchoredPosition + position, reward, 14);
            _effects.ShowText("+" + RetroUi.Megabytes((long)System.Math.Round(reward)), position + Vector2.up * 50, 40, RewardColor, 2);
        }

        private void AnimateDying()
        {
            for (var i = _dying.Count - 1; i >= 0; i--)
            {
                var view = _dying[i];
                if (!view.AnimateDeath(Time.deltaTime)) continue;

                _dying.RemoveAt(i);
                view.Shatter(_effects);
                Release(view);
            }
        }

        private void Render(double cursorX, double cursorY)
        {
            _hud.Refresh(_run);
            _cursor.Render(ToBoard(cursorX, cursorY), (float)_run.Stats[StatId.AutoRadius] * 2 * CellSize);

            while (_helpers.Count < _run.HelperCount) _helpers.Add(RunCursor.CreatePointer(_cursorLayer, 26));
            for (var i = 0; i < _helpers.Count; i++)
            {
                var (x, y) = _run.GetHelperPosition(i);
                _helpers[i].anchoredPosition = ToBoard(x, y);
            }
        }

        private void UpdateAugments()
        {
            if (_augmentWindow.IsOpen)
            {
                _augmentWindow.Animate(Time.deltaTime);
                ReadAugmentKeys();
                return;
            }

            _augmentDelay -= Time.deltaTime;
            if (_augmentDelay <= 0) OpenAugments();
        }

        private void OpenAugments()
        {
            Cursor.visible = true;
            _clickPending = false;
            _augmentWindow.Show(_run, _session.Data.Config.augmentMaxStacks);
            _sounds.Play(Sound.Choices);
        }

        private void ReadAugmentKeys()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            KeyControl[] keys = { keyboard.digit1Key, keyboard.digit2Key, keyboard.digit3Key };
            for (var i = 0; i < keys.Length && i < _run.AugmentChoices.Count; i++)
            {
                if (!keys[i].wasPressedThisFrame) continue;
                ChooseAugment(i);
                return;
            }
        }

        private void ChooseAugment(int index)
        {
            if (_run.Phase != RunPhase.ChoosingAugment || !_augmentWindow.IsReady) return;

            var chosenId = _run.AugmentChoices[index].id;
            _run.ChooseAugment(index);
            _sounds.Play(Sound.Augment);
            _hud.RefreshAugments(_run, _session.Data.Augments, chosenId);
            _augmentWindow.Hide();
            Cursor.visible = false;
        }

        private void FinishRun(string message)
        {
            Cursor.visible = true;
            _sounds.Play(Sound.TimeUp);
            foreach (var layer in _skillLayers) layer.gameObject.SetActive(false); // 더는 움직이지 않으므로 숨긴다
            _result = _run.CreateResult();
            var isNewRecord = _result.Reward > _session.Profile.BestReward;
            var config = _session.Data.Config;
            _effects.ShowText(message, ToBoard(config.gridWidth / 2.0, config.gridHeight / 2.0), 64, Color.white, 2);
            _resultWindow = new ResultWindow(_board.parent, _result, isNewRecord, _sounds, Continue);
            SaveAsync().Forget();
        }

        private async UniTaskVoid SaveAsync()
        {
            _isSaving = true;
            _resultWindow.ShowSaving();
            var isSaved = await _session.FinishRunAsync(_result, destroyCancellationToken);
            _isSaving = false;
            if (isSaved) _resultWindow.ShowSaved();
            else if (_session.HasUnsavedRuns) _resultWindow.ShowQueued();
            else _resultWindow.ShowRejected();
        }

        private void Continue()
        {
            if (_isSaving || !_resultWindow.IsReady) return;
            _sounds.Play(Sound.Button); // Space로 넘어갈 때도 누른 소리가 난다
            SceneManager.LoadScene(SceneNames.Lobby);
        }

        private RectTransform CreateLayer(string layerName) =>
            RetroUi.Rect(_board, layerName, 0, 0, _board.sizeDelta.x, _board.sizeDelta.y);

        private Vector2 ToBoard(double x, double y) =>
            new Vector2((float)x * CellSize, ((float)y - _session.Data.Config.gridHeight) * CellSize);
    }
}
