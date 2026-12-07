using Tanks.Shared.Teams;

namespace Tanks.Shared.GameModes
{
    public interface IGameModeBehaviourService : INetworkBehaviourExtended
    {
        void MoveToNextRound();
        void EndGame(TeamId winningTeamId);
    }
}
