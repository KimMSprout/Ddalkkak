using Game.Application;

namespace Game.Presentation
{
    public sealed class RunSceneRoot : SceneRoot
    {
        private AppServices _services;

        public override void Initialize(AppServices services)
        {
            _services = services;
        }
    }
}
