using Tanks.Shared.Entities;

namespace Tanks.Shared.Teams
{
    public interface ITeamParticipantBehaviour : INetworkBehaviourExtended
    {
        IEntityBehaviour Entity { get; }
        ulong TeammateId { get; }

        Team BelongsTo { get; }
        PlayerState State { get; }
    }
}
