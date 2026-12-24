using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Game.Presentation
{
    public sealed class LoginSceneRoot : SceneRoot
    {
        private const int MinPasswordLength = 6;
        private const int MaxPasswordLength = 64;

        private GameSession _session;
        private GameSounds _sounds;
        private TMP_InputField _id;
        private TMP_InputField _password;
        private TextMeshProUGUI _message;
        private Button _signIn;
        private Button _signUp;
        private bool _isBusy;

        public override void Initialize(AppServices services, GameSounds sounds)
        {
            _session = services.Session;
            _sounds = sounds;
            _sounds.PlayMusic(Music.Main);

            var stage = RetroUi.CreateStage(transform);
            RetroUi.Label(stage, "딸깍", 120, 0, 60, 1280, 150, TextAlignmentOptions.Center, true).color = Color.white;

            var content = RetroUi.Window(stage, "사용자 로그온", 430, 230, 420, 260);
            RetroUi.Label(content, "아이디", 16, 16, 22, 90, 36);
            _id = RetroUi.InputField(content, 110, 22, 270, 36, AccountId.MaxLength, false);
            RetroUi.Label(content, "비밀번호", 16, 16, 70, 90, 36);
            _password = RetroUi.InputField(content, 110, 70, 270, 36, MaxPasswordLength, true);
            _message = RetroUi.Label(content, "", 14, 16, 114, 370, 40);

            _signIn = RetroUi.Button(content, "로그인", 110, 164, 130, 36, () => Submit(_session.SignInAsync));
            _signUp = RetroUi.Button(content, "가입", 250, 164, 130, 36, () => Submit(_session.SignUpAsync));
            ShowHint("처음이면 아이디와 비밀번호를 정하고 가입을 누르세요.");
            _id.onValueChanged.AddListener(_ => PlayKey());
            _password.onValueChanged.AddListener(_ => PlayKey());
            _id.Select();
        }

        private void PlayKey() => _sounds.Play(Sound.Key, UnityEngine.Random.Range(0.92f, 1.1f));

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || _session == null) return;

            if (keyboard.tabKey.wasPressedThisFrame) (_id.isFocused ? _password : _id).Select();
            if (keyboard.enterKey.wasPressedThisFrame) Submit(_session.SignInAsync);
        }

        private void Submit(Func<string, string, CancellationToken, UniTask<AuthStatus>> authenticate)
        {
            if (_isBusy) return;

            if (!AccountId.IsValid(_id.text))
                ShowError($"아이디는 영문 소문자와 숫자 {AccountId.MinLength}~{AccountId.MaxLength}자입니다.");
            else if (_password.text.Length < MinPasswordLength)
                ShowError($"비밀번호는 {MinPasswordLength}자 이상이어야 합니다.");
            else
            {
                _sounds.Play(Sound.Button); // Enter로 보낼 때도 누른 소리가 난다
                SubmitAsync(authenticate, destroyCancellationToken).Forget();
            }
        }

        private async UniTaskVoid SubmitAsync(Func<string, string, CancellationToken, UniTask<AuthStatus>> authenticate, CancellationToken ct)
        {
            SetBusy(true);
            ShowHint("연결하는 중...");
            var status = await authenticate(_id.text, _password.text, ct);
            SetBusy(false);

            switch (status)
            {
                case AuthStatus.Success:
                    _sounds.Play(Sound.Installed);
                    SceneManager.LoadScene(SceneNames.Lobby);
                    break;
                case AuthStatus.IdTaken:
                    ShowError("이미 쓰고 있는 아이디입니다.");
                    break;
                case AuthStatus.WrongCredentials:
                    ShowError("아이디 또는 비밀번호가 맞지 않습니다.");
                    break;
                default:
                    ShowError("서버에 연결하지 못했습니다. 잠시 뒤 다시 시도하세요.");
                    break;
            }
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            RetroUi.SetEnabled(_signIn, !busy);
            RetroUi.SetEnabled(_signUp, !busy);
        }

        private void ShowHint(string text)
        {
            _message.color = RetroUi.MutedColor;
            _message.text = text;
        }

        private void ShowError(string text)
        {
            _sounds.Play(Sound.Denied);
            _message.color = RetroUi.AlertColor;
            _message.text = text;
        }
    }
}
