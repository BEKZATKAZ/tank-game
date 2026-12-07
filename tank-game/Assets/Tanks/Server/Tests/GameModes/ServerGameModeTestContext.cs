using NSubstitute;
using System;
using System.Collections.Generic;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Server.GameModes;
using Tanks.Shared.GameModes;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;

namespace Tanks.Server.Tests.GameModes
{
    internal sealed class ServerGameModeTestContext : IDisposable
    {
        public ServerGameModeTestContext(
            GameModeType mode, MapGenerationSettings map)
        {
            Sessions.GetSettings().Returns(_ => Settings);
            Settings = new SessionSettings { GameMode = mode, MapGeneration = map };

            TeamService.GetAllTeams().Returns(_teams.Values);
            TeamService.GetTeam(Arg.Any<TeamId>())
                .Returns(call => _teams[call.Arg<TeamId>()]);

            TeamService
                .When(service => service.CreateTeamEveryoneRpc(Arg.Any<TeamId>()))
                .Do(call =>
                {
                    TeamId id = call.Arg<TeamId>();
                    _teams.Add(id, new Team(id));
                });

            TeamService.When(service => service.AddTeamScoreEveryoneRpc(
                    Arg.Any<TeamId>(), Arg.Any<int>()))
                .Do(call => _teams[call.Arg<TeamId>()].AddScore(call.Arg<int>()));

            Behaviour.IsServer.Returns(true);
            Teams = new TeamsMode(Clients, Modes);
            Deathmatch = new DeathmatchMode(Clients, Modes);

            Teams.Construct(TeamService, Sessions, Bus);
            Deathmatch.Construct(TeamService, Sessions, Bus);
            Teams.Initialize(Behaviour);
            Deathmatch.Initialize(Behaviour);
        }

        public IGameModeBehaviourService Behaviour { get; } =
            Substitute.For<IGameModeBehaviourService>();

        public ISessionSettingsService Sessions { get; } =
            Substitute.For<ISessionSettingsService>();

        public ITeamBehaviourService TeamService { get; } =
            Substitute.For<ITeamBehaviourService>();

        public ConnectedClientService Clients { get; } =
            new ConnectedClientService();

        public ServerGameModeService Modes { get; } = new ServerGameModeService();
        public IMessageBus Bus { get; } = new MessageBus();
        public TeamsMode Teams { get; }
        public DeathmatchMode Deathmatch { get; }
        public ServerGameModeBase ActiveMode => Modes.GetActiveMode();
        public SessionSettings Settings { get; set; }

        private readonly Dictionary<TeamId, Team> _teams =
            new Dictionary<TeamId, Team>();

        public void AddClient(ulong id, int teamIndex = 0)
        {
            ClientData data = new ClientData($"Player {id}", teamIndex: teamIndex);

            Clients.AddClient(id, data);
        }

        public void Dispose()
        {
            Teams.Destroy();
            Deathmatch.Destroy();
        }
    }
}
