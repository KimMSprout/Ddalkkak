using Game.Application;
using UnityEngine;

namespace Game.Presentation
{
    /// <summary>
    /// 씬마다 하나씩 두는 진입점. 씬이 로드되면 Bootstrap이 Initialize를 부른다.
    /// Awake 이후, Start 이전에 불리므로 서비스는 Initialize부터 쓴다.
    /// </summary>
    public abstract class SceneRoot : MonoBehaviour
    {
        public abstract void Initialize(AppServices services, GameSounds sounds);
    }
}
