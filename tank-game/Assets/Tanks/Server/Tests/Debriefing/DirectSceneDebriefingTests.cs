using Newtonsoft.Json;
using NSubstitute;
using NUnit.Framework;
using System.Text;
using Tanks.Core.Common.Scenes;
using Tanks.Core.Debriefing;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Server.Bootstrap;
using Tanks.Server.Debriefing;
using Tanks.Server.Tests.Helpers;
using Tanks.Shared;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Unity.Netcode;

namespace Tanks.Server.Tests.Debriefing
{
    public sealed class DirectSceneDebriefingTests
    {
        [Test]
        public void DirectSceneClients_JoinWithoutSubmittingOrDeliveringRewards()
        {
            ITeamBehaviourService teams = Substitute.For<ITeamBehaviourService>();
            IDebriefingService backend = Substitute.For<IDebriefingService>();
            IMessageBus bus = Substitute.For<IMessageBus>();
            IGameStartBehaviour behaviour = Substitute.For<IGameStartBehaviour>();
            var settings = Substitute.For<ISessionSettingsService>();

            ConnectedClientService clients = new();
            Team team = new(new TeamId(1));
            DebriefingTestClockService clock = new();
            MatchDebriefingSettings debriefingSettings = new();

            teams.GetAllTeams().Returns(new[] { team });

            PlayerConnector connector = new(new ClientConnectionValidator(),
                clients, settings, teams, new ServerLobbyTeams());

            for (ulong id = 1; id <= 2; id++)
            {
                GameplaySessionService session = new();

                session.Begin(true, null);

                ClientConnectionPayload payload = new()
                {
                    PlayerId = session.PlayerId,
                    DisplayName = "Editor client",
                    IsDirectSceneTest = true
                };

                byte[] data = Encoding.UTF8.GetBytes(
                    JsonConvert.SerializeObject(payload));

                NetworkManager.ConnectionApprovalResponse response = new();

                connector.ApprovalCheck(new()
                {
                    ClientNetworkId = id, Payload = data
                }, response);

                Assert.That(response.Approved, Is.True);
                team.AddPlayer(id, payload.DisplayName);
            }

            MatchDebriefingSubmissionService submission = new(backend, clock);

            MatchDebriefingResults component = new(bus, teams, clients,
                submission, clock, debriefingSettings);

            component.Initialize(behaviour);
            component.Handle(new GameStartedFromServer(), null);
            component.Handle(new EndGameFromServer { MatchId = "match" }, null);

            Assert.That(clients.ConnectedClientCount, Is.EqualTo(2));
            Assert.That(backend.ReceivedCalls(), Is.Empty);

            behaviour.DidNotReceive().SendDebriefing(
                Arg.Any<ulong>(), Arg.Any<string>(), Arg.Any<string>());
            behaviour.DidNotReceive().DisconnectClient(Arg.Any<ulong>());

            component.Destroy();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void CompletedMatch_DisconnectsAfterAcknowledgmentOrTimeout(
            bool acknowledges)
        {
            const ulong CLIENT_ID = 1;
            const string PLAYER_ID = "player";
            const string MATCH_ID = "match";

            ITeamBehaviourService teams = Substitute.For<ITeamBehaviourService>();
            IMessageBus bus = Substitute.For<IMessageBus>();
            IGameStartBehaviour behaviour = Substitute.For<IGameStartBehaviour>();
            IMatchDebriefingSubmissionService submission =
                Substitute.For<IMatchDebriefingSubmissionService>();

            ConnectedClientService clients = new ConnectedClientService();
            Team team = new Team(new TeamId(1));
            DebriefingTestClockService clock = new DebriefingTestClockService();
            MatchDebriefingSettings settings = new MatchDebriefingSettings();
            DebriefingPlayerResult[] results =
            {
                new DebriefingPlayerResult { PlayerId = PLAYER_ID }
            };

            clients.AddClient(CLIENT_ID, new ClientData("Player", playerId: PLAYER_ID));
            team.AddPlayer(CLIENT_ID, "Player");
            teams.GetAllTeams().Returns(new[] { team });

            submission.SubmitAsync(
                    MATCH_ID, Arg.Any<PlayerDebriefingPayload[]>(), Arg.Any<float>())
                .Returns(results);

            MatchDebriefingResults component = new MatchDebriefingResults(
                bus, teams, clients, submission, clock, settings);

            component.Initialize(behaviour);
            component.Handle(new GameStartedFromServer(), null);
            component.Handle(new EndGameFromServer { MatchId = MATCH_ID }, null);

            behaviour.Received(1).SendDebriefing(
                CLIENT_ID, MATCH_ID, Arg.Any<string>());

            behaviour.DidNotReceive().DisconnectClient(CLIENT_ID);

            if (acknowledges)
            {
                component.Handle(new DebriefingAcknowledged
                {
                    MatchId = MATCH_ID,
                    ClientId = CLIENT_ID
                });
            }

            float elapsed = acknowledges
                ? settings.AcknowledgmentTimeoutSeconds / 2
                : settings.AcknowledgmentTimeoutSeconds;

            clock.Advance(elapsed);

            behaviour.Received(1).DisconnectClient(CLIENT_ID);
            component.Destroy();
        }
    }
}
