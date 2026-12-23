namespace Game.Application
{
    /// <summary>Bootstrap이 만들어 각 씬에 넘기는 서비스 묶음.</summary>
    public sealed class AppServices
    {
        public AppServices(GameSession session)
        {
            Session = session;
        }

        public GameSession Session { get; }
    }
}
