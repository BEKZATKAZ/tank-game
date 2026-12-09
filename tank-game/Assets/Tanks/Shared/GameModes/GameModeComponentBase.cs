using System.Linq;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using VContainer;

namespace Tanks.Shared.GameModes
{
    public struct RoundEnded
    {
        
    }

    public abstract class GameModeComponentBase :
        NetworkComponent<IGameModeBehaviourService>,
        IMessageHandler<Died>,
        IMessageSender
    {
        protected ITeamBehaviourService TeamService { get; private set; }
        protected ISessionSettingsService SettingsService { get; private set; }
        protected IMessageBus Bus { get; private set; }

        protected abstract GameModeType TargetGameMode { get; }

        protected bool IsTargetMode =>
            TargetGameMode == SettingsService.GetSettings().GameMode;

        [Inject]
        public void Construct(
            ITeamBehaviourService teamService,
            ISessionSettingsService settingsService,
            IMessageBus bus)
        {
            TeamService = teamService;
            SettingsService = settingsService;
            Bus = bus;
        }

        public void Handle(Died message, IMessageSender sender)
        {
            ITeamParticipantBehaviour participant =
                message.Target.GetBehaviour<ITeamParticipantBehaviour>();

            if (participant is null) return;

            participant.State?.SetEliminated(true);
            OnPlayerEliminated(message);
        }

        public int GetAliveTeamCount()
        {
            return TeamService
                .GetAllTeams()
                .Count(x => x.Players.Any(x => x.IsEliminated == false));
        }

        public void EndRound()
        {
            Bus.Publish(new RoundEnded(), this);
            Behaviour.EmitMessage(new RoundEnded());
        }

        public void MoveToNextRoundOrEnd()
        {
            if (Behaviour.IsServer == false) return;
            int maxScore = SettingsService.GetSettings().MaxScore;

            Team winningTeam = TeamService
                .GetAllTeams()
                .FirstOrDefault(x => x.Score.Value >= maxScore);
            
            if (winningTeam != null)
            {
                Behaviour.EndGame(winningTeam.Id);
                return;
            }

            Behaviour.MoveToNextRound();
        }

        protected override void OnDestroy()
        {
            if (IsTargetMode)
            {
                Bus.UnregisterHandler<Died>(this);
            }

            base.OnDestroy();
        }

        protected override void OnInitialize()
        {
            if (IsTargetMode == false)
            {
                IsEnabled = false;
                return;
            }

            Bus.RegisterHandler<Died>(this);
        }

        protected virtual void OnPlayerEliminated(Died message) { }
    }
}
