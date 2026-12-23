using System.Text;
using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace Game.Infrastructure
{
    public readonly struct SupabaseResponse
    {
        public SupabaseResponse(long status, string body)
        {
            Status = status;
            Body = body;
        }

        public long Status { get; } // 연결하지 못했으면 0
        public string Body { get; }

        public bool IsSuccess => Status >= 200 && Status < 300;

        /// <summary>서버가 요청을 읽고 거절했다. 같은 요청을 다시 보내도 결과가 같다.</summary>
        public bool IsRejected => Status >= 400 && Status < 500 && Status != 401 && Status != 408 && Status != 429;

        public T Read<T>() => JsonUtility.FromJson<T>(Body);
    }

    public interface ISupabaseHttp
    {
        /// <param name="json">null이면 GET, 아니면 POST로 보낸다.</param>
        /// <param name="accessToken">로그인 전이면 null.</param>
        UniTask<SupabaseResponse> SendAsync(string path, string json, string accessToken, CancellationToken ct);
    }

    public sealed class SupabaseHttp : ISupabaseHttp
    {
        private const int TimeoutSeconds = 10;

        private readonly string _url;
        private readonly string _key;

        public SupabaseHttp(string url, string key)
        {
            _url = url;
            _key = key;
        }

        public async UniTask<SupabaseResponse> SendAsync(string path, string json, string accessToken, CancellationToken ct)
        {
            using var request = new UnityWebRequest(_url + path, json == null ? UnityWebRequest.kHttpVerbGET : UnityWebRequest.kHttpVerbPOST);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.timeout = TimeoutSeconds;
            request.SetRequestHeader("apikey", _key);
            if (accessToken != null) request.SetRequestHeader("Authorization", "Bearer " + accessToken);
            // PostgREST가 배열 대신 한 행을 객체로 돌려주게 한다
            if (path.StartsWith("/rest/")) request.SetRequestHeader("Accept", "application/vnd.pgrst.object+json");
            if (json != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(json));
                request.SetRequestHeader("Content-Type", "application/json");
            }

            try
            {
                await request.SendWebRequest().ToUniTask(cancellationToken: ct);
            }
            catch (UnityWebRequestException)
            {
                // 4xx, 5xx, 연결 실패는 아래에서 상태 코드로 구분한다
            }

            return new SupabaseResponse(request.responseCode, request.downloadHandler.text);
        }
    }
}
