using Game.Application;

namespace Game.Presentation
{
    public sealed class LobbySceneRoot : SceneRoot
    {
        private AppServices _services;

        public override void Initialize(AppServices services)
        {
            _services = services;
        }
    }
}
