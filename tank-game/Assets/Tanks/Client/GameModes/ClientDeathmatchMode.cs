using Tanks.Core.Lobbies.Sessions;

namespace Tanks.Client.GameModes
{
    public sealed class ClientDeathmatchMode : ClientTeamsMode
    {
        protected override GameModeType TargetGameMode => GameModeType.Deathmatch;
    }
}
