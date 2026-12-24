using Game.Application;
using Game.Domain;
using Game.Infrastructure;
using Game.Presentation;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Bootstrap
{
    /// <summary>
    /// 컴포지션 루트. 모든 서비스를 여기서만 new로 만든다.
    /// Boot 씬에 하나만 두며, 씬이 바뀌어도 유지된다.
    /// </summary>
    public sealed class GameBootstrap : MonoBehaviour
    {
        [SerializeField, Tooltip("에디터에서 서버 없이 플레이한다. 재생을 멈추면 진행 상황이 사라진다.")]
        private bool _useLocalMock = false;

        private AppServices _services;
        private GameSounds _sounds;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _sounds = gameObject.AddComponent<GameSounds>();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            _services = new AppServices(UnityEngine.Application.isEditor && _useLocalMock ? CreateMockSession() : CreateSession());
            SceneManager.LoadScene(SceneNames.Login);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private static GameSession CreateSession()
        {
            var client = new SupabaseClient(new SupabaseHttp(SupabaseProject.Url, SupabaseProject.PublishableKey));
            return new GameSession(new SupabaseMasterDataSource(client), new SupabaseAuthBackend(client),
                new SupabaseProgressBackend(client, new PendingRuns()));
        }

        private static GameSession CreateMockSession()
        {
            var backend = new LocalMockBackend(new MasterData(MasterDataJson.LoadDefaultTables()));
            return new GameSession(new ResourcesMasterDataSource(), backend, backend);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent<SceneRoot>(out var sceneRoot)) sceneRoot.Initialize(_services, _sounds);
            }
        }
    }
}
