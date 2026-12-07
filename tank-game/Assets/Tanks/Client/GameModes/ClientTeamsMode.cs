using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.GameModes;

namespace Tanks.Client.GameModes
{
    public class ClientTeamsMode : GameModeComponentBase
    {
        protected override GameModeType TargetGameMode => GameModeType.Teams;

        protected override void OnPlayerEliminated(Died message)
        {
            if (GetAliveTeamCount() > 1) return;
            EndRound();
        }
    }
}