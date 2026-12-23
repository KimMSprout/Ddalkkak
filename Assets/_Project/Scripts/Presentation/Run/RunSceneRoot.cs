using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Application;
using Game.Domain;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Presentation
{
    /// <summary>판 화면. 입력을 시뮬레이션에 넣고 결과를 그리기만 한다.</summary>
    public sealed class RunSceneRoot : SceneRoot
    {
        private const float CellSize = 78;
        private const float BoardX = 16;
        private const float BoardY = 50;
        private const float MaxFrameSeconds = 0.1f; // 탭을 벗어났다 와도 시간이 한꺼번에 흐르지 않게 한다

        private static readonly Color RewardColor = new Color32(255, 225, 90, 255);
        private static readonly Color CriticalColor = new Color32(255, 90, 60, 255);
        private static readonly Color TimeColor = new Color32(130, 255, 150, 255);

        private readonly Dictionary<int, RunFileView> _views = new Dictionary<int, RunFileView>();
        private readonly Stack<RunFileView> _pool = new Stack<RunFileView>();
        private readonly List<RectTransform> _helpers = new List<RectTransform>();

        private GameSession _session;
        private RunSimulation _run;
        private RectTransform _board;
        private RectTransform _iconLayer;
        private RectTransform _popupLayer;
        private RectTransform _cursorLayer;
        private RectTransform _cursor;
        private RectTransform _radius;
        private RunHud _hud;
        private RunEffects _effects;
        private AugmentWindow _augmentWindow;
        private ResultWindow _resultWindow;
        private RunResult _result;
        private Camera _camera;
        private float _accumulator;
        private bool _clickPending;
        private bool _isSaving;

        public override void Initialize(AppServices services)
        {
            _session = services.Session;
            _run = _session.StartRun();
            _camera = Camera.main;

            var stage = RetroUi.CreateStage(transform);
            var config = _session.Data.Config;
            _board = RetroUi.Rect(stage, "Board", BoardX, BoardY, config.gridWidth * CellSize, config.gridHeight * CellSize);
            _iconLayer = CreateLayer("Icons");
            _popupLayer = CreateLayer("Popups");
            _effects = new RunEffects(CreateLayer("Effects"));
            _cursorLayer = CreateLayer("Cursors");
            _radius = CreateCursor("radius", new Vector2(0.5f, 0.5f), 0);
            _radius.GetComponent<Image>().color = new Color(1, 1, 1, 0.6f);
            _cursor = CreateCursor("cursor", new Vector2(0.06f, 0.94f), 40);

            _hud = new RunHud(stage, _session.Data.Folder(_session.SelectedFolderId).displayName);
            _augmentWindow = new AugmentWindow(stage, ChooseAugment);
            ShowEvents();
            Render();
            Cursor.visible = false;
        }

        private void OnDestroy() => Cursor.visible = true;

        private void Update()
        {
            if (_run == null) return;

            _effects.Update(Time.deltaTime);
            foreach (var view in _views.Values) view.Animate(Time.deltaTime);

            switch (_run.Phase)
            {
                case RunPhase.Playing:
                    Play();
                    break;
                case RunPhase.ChoosingAugment:
                    ReadAugmentKeys();
                    break;
                case RunPhase.Finished:
                    if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Continue();
                    break;
            }
        }

        private void Play()
        {
            var pointer = Pointer.current;
            var (x, y) = ReadCursor(pointer);
            if (pointer != null && pointer.press.wasPressedThisFrame) _clickPending = true;

            _accumulator += Mathf.Min(Time.deltaTime, MaxFrameSeconds);
            while (_accumulator >= RunSimulation.TickSeconds && _run.Phase == RunPhase.Playing)
            {
                _accumulator -= (float)RunSimulation.TickSeconds;
                _run.Step(new RunInput(x, y, _clickPending));
                _clickPending = false;
                ShowEvents();
            }

            Render();
            if (_run.Phase == RunPhase.ChoosingAugment) OpenAugments();
            else if (_run.Phase == RunPhase.Finished) FinishRun();
        }

        private (double X, double Y) ReadCursor(Pointer pointer)
        {
            if (pointer == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _board, pointer.position.ReadValue(), _camera, out var local))
                return (_run.CursorX, _run.CursorY);

            return (local.x / CellSize, _session.Data.Config.gridHeight + local.y / CellSize);
        }

        private void ShowEvents()
        {
            foreach (var runEvent in _run.Events)
            {
                var file = runEvent.File;
                switch (runEvent.Type)
                {
                    case RunEventType.FileSpawned:
                        var view = _pool.Count > 0 ? _pool.Pop() : new RunFileView(_iconLayer);
                        view.Bind(file, file.Kind == FileKind.Popup ? _popupLayer : _iconLayer, ToBoard(file.X, file.Y), CellSize);
                        _views.Add(file.Id, view);
                        break;
                    case RunEventType.FileDamaged:
                        _views[file.Id].Refresh(file);
                        _views[file.Id].Punch();
                        _effects.ShowText(runEvent.Value.ToString("0.#"), ToBoard(file.X, file.Y), runEvent.IsCritical ? 26 : 15,
                            runEvent.IsCritical ? CriticalColor : Color.white);
                        break;
                    case RunEventType.FileInfected:
                        _views[file.Id].Refresh(file);
                        break;
                    case RunEventType.FileDestroyed:
                        ShowDestroyed(file, runEvent.Value);
                        break;
                    case RunEventType.TimeExtended:
                        _effects.ShowText($"+{runEvent.Value:0.#}초", ToBoard(_run.CursorX, _run.CursorY + 0.8), 24, TimeColor);
                        break;
                }
            }
        }

        private void ShowDestroyed(RunFile file, double reward)
        {
            _views.Remove(file.Id, out var view);
            view.Hide();
            _pool.Push(view);

            var position = ToBoard(file.X, file.Y);
            var isBig = file.Width > 1;
            _effects.Burst(position, isBig ? 20 : 7, isBig ? RewardColor : new Color32(150, 190, 255, 255));
            if (reward > 0) _effects.ShowText("+" + RetroUi.Megabytes((long)System.Math.Round(reward)), position + Vector2.up * 22, isBig ? 30 : 18, RewardColor);
        }

        private void Render()
        {
            _hud.Refresh(_run);
            var position = ToBoard(_run.CursorX, _run.CursorY);
            _cursor.anchoredPosition = position;
            _radius.anchoredPosition = position;
            _radius.sizeDelta = Vector2.one * ((float)_run.Stats[StatId.AutoRadius] * 2 * CellSize);

            while (_helpers.Count < _run.HelperCount) _helpers.Add(CreateCursor("cursor", new Vector2(0.06f, 0.94f), 26));
            for (var i = 0; i < _helpers.Count; i++)
            {
                var (x, y) = _run.GetHelperPosition(i);
                _helpers[i].anchoredPosition = ToBoard(x, y);
            }
        }

        private void OpenAugments()
        {
            Cursor.visible = true;
            _clickPending = false;
            _augmentWindow.Show(_run, _session.Data.Config.augmentMaxStacks);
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
            if (_run.Phase != RunPhase.ChoosingAugment) return;

            _run.ChooseAugment(index);
            _hud.RefreshAugments(_run, _session.Data.Augments);
            _augmentWindow.Hide();
            Cursor.visible = false;
        }

        private void FinishRun()
        {
            Cursor.visible = true;
            _result = _run.CreateResult();
            var isNewRecord = _result.Reward > _session.Profile.BestReward;
            _resultWindow = new ResultWindow(_board.parent, _result, isNewRecord, Continue);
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
            if (!_isSaving) SceneManager.LoadScene(SceneNames.Lobby);
        }

        private RectTransform CreateLayer(string layerName) =>
            RetroUi.Rect(_board, layerName, 0, 0, _board.sizeDelta.x, _board.sizeDelta.y);

        private RectTransform CreateCursor(string sprite, Vector2 pivot, float size)
        {
            var rect = RetroUi.Image(_cursorLayer, sprite, sprite, 0, 0, size, size).rectTransform;
            rect.pivot = pivot;
            return rect;
        }

        private Vector2 ToBoard(double x, double y) =>
            new Vector2((float)x * CellSize, ((float)y - _session.Data.Config.gridHeight) * CellSize);
    }
}
