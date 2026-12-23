using Game.Application;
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
        private AppServices _services;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            _services = CreateServices();
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        private void Start()
        {
            SceneManager.LoadScene(SceneNames.Login);
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        // Supabase 구현이 생기면 여기서 교체한다.
        private static AppServices CreateServices()
        {
            var backend = new LocalMockBackend();
            return new AppServices(backend);
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.TryGetComponent<SceneRoot>(out var sceneRoot)) sceneRoot.Initialize(_services);
            }
        }
    }
}
