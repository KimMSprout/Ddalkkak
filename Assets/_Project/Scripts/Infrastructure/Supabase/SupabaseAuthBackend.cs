using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Application;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>Supabase Auth는 이메일 기반이라, 아이디를 존재하지 않는 도메인의 이메일로 바꿔 보낸다.</summary>
    public sealed class SupabaseAuthBackend : IAuthBackend
    {
        // DB의 create_player_profile 트리거도 같은 도메인을 확인한다
        private const string EmailDomain = "@users.ddalkkak.invalid";

        [Serializable]
        private sealed class Credentials
        {
            public string email;
            public string password;
        }

        [Serializable]
        private sealed class AuthError
        {
            public string error_code;
        }

        private readonly SupabaseClient _client;

        public SupabaseAuthBackend(SupabaseClient client)
        {
            _client = client;
        }

        public UniTask<AuthStatus> SignUpAsync(string id, string password, CancellationToken ct) =>
            AuthenticateAsync("/auth/v1/signup", id, password, ct);

        public UniTask<AuthStatus> SignInAsync(string id, string password, CancellationToken ct) =>
            AuthenticateAsync("/auth/v1/token?grant_type=password", id, password, ct);

        private async UniTask<AuthStatus> AuthenticateAsync(string path, string id, string password, CancellationToken ct)
        {
            var json = JsonUtility.ToJson(new Credentials { email = id + EmailDomain, password = password });
            var response = await _client.AuthenticateAsync(path, json, id, ct);
            if (response.IsSuccess && _client.AccountId == id) return AuthStatus.Success;

            var error = response.IsRejected ? response.Read<AuthError>().error_code : null;
            if (error == "user_already_exists" || error == "email_exists") return AuthStatus.IdTaken;
            if (error == "invalid_credentials") return AuthStatus.WrongCredentials;

            Debug.LogError($"로그인 요청에 실패했습니다: HTTP {response.Status} {error}");
            return AuthStatus.NetworkError;
        }
    }
}
