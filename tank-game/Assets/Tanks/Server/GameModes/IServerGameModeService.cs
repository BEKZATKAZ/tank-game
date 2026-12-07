namespace Tanks.Server.GameModes
{
    public interface IServerGameModeService
    {
        void Register(ServerGameModeBase mode);
        void Unregister(ServerGameModeBase mode);
        ServerGameModeBase GetActiveMode();
    }
}
