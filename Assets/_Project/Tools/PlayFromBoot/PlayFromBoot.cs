using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Game.PlayFromBoot
{
    /// <summary>
    /// 서비스는 Boot 씬에서만 만들어지므로, 어느 게임 씬에서 재생해도 Boot부터 시작하게 한다.
    /// 빌드 목록에 없는 씬은 그 씬 그대로 재생한다.
    /// </summary>
    [InitializeOnLoad]
    public static class PlayFromBoot
    {
        static PlayFromBoot() => EditorApplication.playModeStateChanged += OnPlayModeStateChanged;

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change != PlayModeStateChange.ExitingEditMode) return;

            var scenes = EditorBuildSettings.scenes;
            var isGameScene = scenes.Any(scene => scene.path == SceneManager.GetActiveScene().path);
            EditorSceneManager.playModeStartScene =
                isGameScene ? AssetDatabase.LoadAssetAtPath<SceneAsset>(scenes[0].path) : null;
        }
    }
}
