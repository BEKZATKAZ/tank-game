using NSubstitute;
using NUnit.Framework;
using System.Collections.Generic;
using Tanks.Core;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Server.Bootstrap;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Teams;
using Unity.Netcode;

namespace Tanks.Server.Tests.Bootstrap
{
    public class PlayerConnectorTests
    {
        private IClientConnectionValidator _validator;
        private IConnectedClientService _clientService;
        private ISessionSettingsService _settings;
        private ITeamBehaviourService _teamService;
        private PlayerConnector _component;
        private ServerLobbyTeams _lobbyTeams;

        [SetUp]
        public void Setup()
        {
            _validator = Substitute.For<IClientConnectionValidator>();
            _clientService = Substitute.For<IConnectedClientService>();
            _settings = Substitute.For<ISessionSettingsService>();
            _teamService = Substitute.For<ITeamBehaviourService>();
            _lobbyTeams = new ServerLobbyTeams();

            _component = new PlayerConnector(
                _validator, _clientService, _settings, _teamService, _lobbyTeams);

            _component.Initialize(Substitute.For<IGameStartBehaviour>());
        }

        [TearDown]
        public void TearDown()
        {
            _component.Destroy();
        }

        [TestCase("host", true)]
        [TestCase("unknown", false)]
        public void TeamsApproval_UsesLobbyAssignment(string player, bool approved)
        {
            Dictionary<string, int> teams = new Dictionary<string, int>
            {
                ["host"] = 4,
                ["guest"] = 2
            };

            _lobbyTeams.SetTeams(teams, teams.Count);
            _validator.Validate(Arg.Any<byte[]>()).Returns(Result.Success(
                new ClientConnectionPayload { PlayerId = player, DisplayName = player }));

            NetworkManager.ConnectionApprovalResponse response =
                new NetworkManager.ConnectionApprovalResponse();

            _component.ApprovalCheck(new NetworkManager.ConnectionApprovalRequest
            {
                ClientNetworkId = 1
            }, response);

            Assert.That(response.Approved, Is.EqualTo(approved));

            if (approved)
            {
                _clientService.Received(1).AddClient(1,
                    Arg.Is<ClientData>(data => data.TeamIndex == teams[player]));
                return;
            }

            _clientService.DidNotReceive().AddClient(Arg.Any<ulong>(), Arg.Any<ClientData>());
        }

        [Test]
        public void Approval_FullSession_Rejects()
        {
            _clientService.ConnectedClientCount.Returns(1);
            _component.OnClientConnected(1);

            var response = new NetworkManager.ConnectionApprovalResponse();
            _component.ApprovalCheck(default, response);

            Assert.AreEqual("session-already-started", response.Reason, "Reason dismatch");
            Assert.False(response.Approved, "Should reject");
        }

        [Test]
        public void Approval_ValidPayload_Approves()
        {
            byte[] data = { 1, 2, 3, 4, 5 };

            var request = new NetworkManager.ConnectionApprovalRequest { Payload = data };
            var response = new NetworkManager.ConnectionApprovalResponse();

            _validator.Validate(data).Returns(Result.Success<ClientConnectionPayload>(default));
            _component.ApprovalCheck(request, response);

            Assert.True(response.Approved, "Should approve");
        }

        [TestCase("some-error")]
        [TestCase("missing-username")]
        public void Approval_InvalidPayload_Rejects(string reason)
        {
            var response = new NetworkManager.ConnectionApprovalResponse();

            _validator.Validate(Arg.Any<byte[]>())
                .Returns(Result.Failure<ClientConnectionPayload>(reason));

            _component.ApprovalCheck(default, response);

            Assert.AreEqual(reason, response.Reason, "Reason dismatch");
            Assert.False(response.Approved, "Should reject");
        }

        [Test]
        public void DuplicateBackendIdentity_IsRejectedBeforeClientRegistration()
        {
            _clientService.GetConnectedClientIds().Returns(new[] { 1UL });
            _clientService.GetClientData(1).Returns(new ClientData("Existing",
                playerId: "same-player"));

            _validator.Validate(Arg.Any<byte[]>()).Returns(Result.Success(
                new ClientConnectionPayload { DisplayName = "Other", PlayerId = "same-player" }));

            NetworkManager.ConnectionApprovalResponse response = new();
            _component.ApprovalCheck(new NetworkManager.ConnectionApprovalRequest
            {
                ClientNetworkId = 2
            }, response);

            Assert.That(response.Approved, Is.False);
            Assert.That(response.Reason, Is.EqualTo("duplicate-player-id"));
            _clientService.DidNotReceive().AddClient(Arg.Any<ulong>(), Arg.Any<ClientData>());
        }

        [TestCase(1ul)]
        [TestCase(5ul)]
        [TestCase(10ul)]
        public void WaitsUntilEveryoneConnects(ulong desiredCount)
        {
            _settings.GetSettings().DesiredPlayerCount.Returns((int)desiredCount);

            for (ulong id = 1; id <= desiredCount; id++)
            {
                _component.OnClientConnected(id);
                _clientService.ConnectedClientCount.Returns((int)id);
            }

            _component.Behaviour.DidNotReceiveWithAnyArgs().PrepareGame();
            _component.OnClientConnected(desiredCount + 1);
            _component.Behaviour.Received(1).PrepareGame();
        }

        [Test]
        public void Disconnect_UnrosteredPlayer_RemovesClientWithoutBroadcasting()
        {
            const ulong PLAYER_ID = 5;

            _clientService.ConnectedClientCount.Returns(1);

            _component.OnClientDisconnected(PLAYER_ID);

            _clientService.Received(1).RemoveClient(PLAYER_ID);
            _teamService.DidNotReceive().RemovePlayerEveryoneRpc(
                Arg.Any<TeamId>(), Arg.Any<ulong>());
        }

        [Test]
        public void Disconnect_RosteredPlayer_BroadcastsRosterRemoval()
        {
            Team team = new Team(new TeamId(3));
            PlayerState player = team.AddPlayer(5, "Player");

            _clientService.ConnectedClientCount.Returns(1);

            _teamService.TryGetTeamByPlayerId(player.PlayerId, out Arg.Any<Team>())
                .Returns(call =>
                {
                    call[1] = team;
                    return true;
                });

            _component.OnClientDisconnected(player.PlayerId);

            _clientService.Received(1).RemoveClient(player.PlayerId);
            _teamService.Received(1).RemovePlayerEveryoneRpc(team.Id, player.PlayerId);
        }
    }
}
