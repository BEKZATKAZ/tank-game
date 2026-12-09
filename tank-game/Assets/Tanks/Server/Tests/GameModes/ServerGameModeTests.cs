using NSubstitute;
using NUnit.Framework;
using System;
using System.Collections;
using System.Diagnostics;
using System.Linq;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Server.GameModes;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.GameModes;
using Tanks.Shared.Teams;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tanks.Server.Tests.GameModes
{
    public sealed class ServerGameModeTests
    {
        private static readonly GameModeType[] _modes =
            { GameModeType.Teams, GameModeType.Deathmatch };

        private static MapGenerationSettings Map => new MapGenerationSettings
        {
            Resolution = new Vector2Int(4, 2),
            WallWidth = 6
        };

        [TestCase(GameModeType.Teams)]
        [TestCase(GameModeType.Deathmatch)]
        public void Registration_SelectsAndClearsActiveMode(GameModeType mode)
        {
            ServerGameModeTestContext context =
                new ServerGameModeTestContext(mode, Map);

            ServerGameModeBase expected = mode == GameModeType.Teams
                ? context.Teams
                : context.Deathmatch;

            using (context)
            {
                Assert.That(context.ActiveMode, Is.SameAs(expected));
            }

            Assert.Throws<InvalidOperationException>(
                () => context.Modes.GetActiveMode());
        }

        [Test]
        public void Registration_RejectsDuplicateAndIgnoresNonOwnerCleanup()
        {
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(GameModeType.Teams, Map);

            Assert.Throws<InvalidOperationException>(
                () => context.Modes.Register(context.Deathmatch));

            context.Modes.Unregister(context.Deathmatch);

            Assert.That(context.ActiveMode, Is.SameAs(context.Teams));
        }

        [TestCase(GameModeType.Teams)]
        [TestCase(GameModeType.Deathmatch)]
        public void SpawnPlayers_CreatesAndRetainsMembership(GameModeType mode)
        {
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(mode, Map);

            IGameStartBehaviour bootstrap = Substitute.For<IGameStartBehaviour>();
            ulong[] clientIds = { 4, 5, 6 };

            context.AddClient(clientIds[0], teamIndex: 1);
            context.AddClient(clientIds[1], teamIndex: 1);
            context.AddClient(clientIds[2], teamIndex: 2);

            bootstrap.When(game => game.SpawnPlayer(
                    Arg.Any<ulong>(), Arg.Any<float2>()))
                .Do(_ =>
                {
                    ulong[] members = context.TeamService.GetAllTeams()
                        .SelectMany(team => team.Players)
                        .Select(player => player.PlayerId)
                        .ToArray();

                    Assert.That(members, Is.EquivalentTo(clientIds));
                });

            context.ActiveMode.SpawnPlayers(bootstrap, Map);

            Team[] initialTeams = context.TeamService.GetAllTeams().ToArray();
            int teamCount = mode == GameModeType.Teams ? 2 : clientIds.Length;

            Assert.That(initialTeams.Length, Is.EqualTo(teamCount));

            Team firstTeam = initialTeams.Single(team =>
                team.Players.Any(player => player.PlayerId == clientIds[0]));

            bool hasTeammate = firstTeam.Players.Any(
                player => player.PlayerId == clientIds[1]);

            Assert.That(hasTeammate, Is.EqualTo(mode == GameModeType.Teams));

            firstTeam.AddScore(3);
            int score = firstTeam.Score.Value;

            context.ActiveMode.DespawnPlayers(bootstrap);
            context.ActiveMode.SpawnPlayers(bootstrap, Map);

            foreach (ulong id in clientIds)
            {
                bootstrap.Received(2).SpawnPlayer(id, Arg.Any<float2>());
            }

            Assert.That(context.TeamService.GetAllTeams(),
                Is.EquivalentTo(initialTeams));
            Assert.That(firstTeam.Score.Value, Is.EqualTo(score));
        }

        [UnityTest]
        public IEnumerator Elimination_AwardsRoundAndEndsMatchAtConfiguredScore(
            [ValueSource(nameof(_modes))] GameModeType mode)
        {
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(mode, Map);

            IGameStartBehaviour bootstrap = Substitute.For<IGameStartBehaviour>();
            IEntityBehaviour target = Substitute.For<IEntityBehaviour>();
            ITeamParticipantBehaviour participant =
                Substitute.For<ITeamParticipantBehaviour>();

            SessionSettings settings = context.Settings;
            settings.MaxScore = 5;
            context.Settings = settings;
            context.AddClient(1, teamIndex: 1);
            context.AddClient(2, teamIndex: 2);
            context.AddClient(3, teamIndex: 3);

            context.ActiveMode.SpawnPlayers(bootstrap, Map);

            Team[] teams = context.TeamService.GetAllTeams().ToArray();
            Team winner = teams.Single(team => team.Players.Single().PlayerId == 1);
            PlayerState firstLoser = teams.SelectMany(team => team.Players)
                .Single(player => player.PlayerId == 2);

            PlayerState lastLoser = teams.SelectMany(team => team.Players)
                .Single(player => player.PlayerId == 3);

            target.GetBehaviour<ITeamParticipantBehaviour>().Returns(participant);
            participant.State.Returns(firstLoser);
            winner.AddScore(settings.MaxScore - 2);
            Died died = new Died { Target = target };

            context.Bus.Publish(died, null);

            Assert.That(firstLoser.IsEliminated, Is.True);
            context.Behaviour.DidNotReceive().EmitMessage(Arg.Any<RoundEnded>());

            participant.State.Returns(lastLoser);
            context.Bus.Publish(died, null);

            Assert.That(lastLoser.IsEliminated, Is.True);
            context.Behaviour.Received(1).EmitMessage(Arg.Any<RoundEnded>());

            yield return WaitForScore(winner, settings.MaxScore - 1);

            Assert.That(winner.Score.Value, Is.EqualTo(settings.MaxScore - 1));
            context.Behaviour.Received(1).MoveToNextRound();
            context.Behaviour.DidNotReceive().EndGame(Arg.Any<TeamId>());

            lastLoser.SetEliminated(false);
            context.Bus.Publish(died, null);
            yield return WaitForScore(winner, settings.MaxScore);

            Assert.That(winner.Score.Value, Is.EqualTo(settings.MaxScore));
            context.Behaviour.Received(1).EndGame(winner.Id);
            context.Behaviour.Received(1).MoveToNextRound();
        }

        private static IEnumerator WaitForScore(Team team, int target)
        {
            Stopwatch timeout = Stopwatch.StartNew();

            while (team.Score.Value < target && timeout.Elapsed.TotalSeconds < 10)
            {
                yield return null;
            }
        }
    }
}
