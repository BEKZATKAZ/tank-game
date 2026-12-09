using Tanks.Shared;
using Tanks.Core.Players;
using Tanks.Shared.Teams;

namespace Tanks.Client.Teams
{
    public sealed class TeamSynchronizer :
        NetworkComponent<ITeamBehaviourService>,
        INetworkMessageHandler<AddPlayerPayload>,
        INetworkMessageHandler<UpdatePlayerPointsPayload>
    {
        public void Handle(AddPlayerPayload message)
        {
            string displayName = message.DisplayName.ToString();
            Team team = Behaviour.GetTeam(message.BelongsTo);

            team.AddPlayer(message.OwnerPlayerId, displayName, new EquippedCosmetics
            {
                Body = message.Body.ToString(),
                Turret = message.Turret.ToString()
            });
        }

        public void Handle(UpdatePlayerPointsPayload message)
        {
            if (Behaviour.TryGetTeamByPlayerId(message.TargetPlayer, out Team team) == false) return;

            PlayerState state = team.GetPlayer(message.TargetPlayer);
            state.OverridePoints(message.Eliminations, message.Assistance, message.Deaths);
        }

        protected override void OnInitialize()
        {
            Behaviour.RegisterMessageHandler<AddPlayerPayload>(this);
            Behaviour.RegisterMessageHandler<UpdatePlayerPointsPayload>(this);
        }
    }
}
