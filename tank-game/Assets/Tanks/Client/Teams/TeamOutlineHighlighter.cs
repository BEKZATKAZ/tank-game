using System.Linq;
using Tanks.Client.Entities;
using Tanks.Shared;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using UnityEngine;

namespace Tanks.Client.Teams
{
    public sealed class TeamOutlineHighlighter : NetworkComponent<ITeamParticipantBehaviour>
    {
        public TeamOutlineHighlighter(ITeamBehaviourService service)
        {
            _service = service;
        }

        private readonly ITeamBehaviourService _service;

        protected override void OnInitialize()
        {
            if (Behaviour.IsLocalPlayer) IsEnabled = false;
        }

        protected override void OnLateTick(int tick, float tickDelta)
        {
            Team targetTeam = Behaviour.BelongsTo;
            if (targetTeam is null) return;

            Team localPlayerTeam = _service
                .GetAllTeams()
                .FirstOrDefault(x => x.Players.Any(x => x.IsLocalPlayer));

            if (localPlayerTeam is null) return;

            if (localPlayerTeam != targetTeam)
            {
                IsEnabled = false;
                return;
            }

            IEntityRenderer entityRenderer = Behaviour
                .GetBehaviour<IEntityBehaviour>()?.Require<IEntityRenderer>();

            if (entityRenderer is null) return;

            MaterialPropertyBlock block = null;

            foreach (SpriteRenderer renderer in entityRenderer.GetAllSpriteRenderers())
            {
                block ??= new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);

                block.SetFloat("_OutlineWidth", 1);
                block.SetColor("_OutlineColor", Color.green);

                renderer.SetPropertyBlock(block);
            }

            IsEnabled = false;
        }
    }
}
