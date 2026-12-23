using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Game.Infrastructure
{
    /// <summary>로그인 토큰을 들고 요청을 보낸다. 토큰이 만료되면 갱신한 뒤 한 번 더 보낸다.</summary>
    public sealed class SupabaseClient
    {
        [Serializable]
        private sealed class Session
        {
            public string access_token;
            public string refresh_token;
        }

        [Serializable]
        private sealed class RefreshRequest
        {
            public string refresh_token;
        }

        private readonly ISupabaseHttp _http;
        private Session _session;

        public SupabaseClient(ISupabaseHttp http)
        {
            _http = http;
        }

        /// <summary>로그인한 아이디. 로그인 전이면 null.</summary>
        public string AccountId { get; private set; }

        /// <summary>가입이나 로그인 요청. 응답에 토큰이 있으면 그 계정으로 전환한다.</summary>
        public async UniTask<SupabaseResponse> AuthenticateAsync(string path, string json, string accountId, CancellationToken ct)
        {
            var response = await _http.SendAsync(path, json, null, ct);
            if (TrySetSession(response)) AccountId = accountId;
            return response;
        }

        public async UniTask<SupabaseResponse> SendAsync(string path, string json, CancellationToken ct)
        {
            var response = await _http.SendAsync(path, json, _session.access_token, ct);
            if (response.Status != 401) return response;

            var refresh = JsonUtility.ToJson(new RefreshRequest { refresh_token = _session.refresh_token });
            if (!TrySetSession(await _http.SendAsync("/auth/v1/token?grant_type=refresh_token", refresh, null, ct))) return response;
            return await _http.SendAsync(path, json, _session.access_token, ct);
        }

        private bool TrySetSession(SupabaseResponse response)
        {
            if (!response.IsSuccess) return false;

            var session = response.Read<Session>();
            if (string.IsNullOrEmpty(session.access_token)) return false;
            _session = session;
            return true;
        }
    }
}
