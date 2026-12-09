using NSubstitute;
using NUnit.Framework;
using System;
using Tanks.Client.Entities;
using Tanks.Client.Teams;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using UnityEngine;

namespace Tanks.Client.Tests.Teams
{
    public sealed class TeamOutlineHighlighterTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void LateTick_RetriesUntilBothTeamsAreKnown(bool delayedTargetTeam)
        {
            ITeamBehaviourService service = Substitute.For<ITeamBehaviourService>();
            var participant = Substitute.For<ITeamParticipantBehaviour>();
            IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
            IEntityRenderer renderer = Substitute.For<IEntityRenderer>();
            Team team = new Team(new TeamId(1));

            PlayerState localPlayer = team.AddPlayer(1, "Local");
            localPlayer.SetLocalPlayer(delayedTargetTeam);
            service.GetAllTeams().Returns(new[] { team });
            participant.BelongsTo.Returns(delayedTargetTeam ? null : team);
            participant.GetBehaviour<IEntityBehaviour>().Returns(entity);
            entity.Require<IEntityRenderer>().Returns(renderer);
            renderer.GetAllSpriteRenderers().Returns(Array.Empty<SpriteRenderer>());

            TeamOutlineHighlighter component = new TeamOutlineHighlighter(service);

            component.Initialize(participant);
            component.LateTick(0, 0);

            Assert.That(component.IsEnabled, Is.True);
            renderer.DidNotReceive().GetAllSpriteRenderers();

            localPlayer.SetLocalPlayer(true);
            participant.BelongsTo.Returns(team);
            component.LateTick(1, 0);

            renderer.Received(1).GetAllSpriteRenderers();
            Assert.That(component.IsEnabled, Is.False);
        }
    }
}
