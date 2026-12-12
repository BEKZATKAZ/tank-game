using System;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Look For Player",
        story: "[Agent] searches for visible enemy [Target]",
        category: "Action/Bot",
        id: "3b6e8c355b3025e4c0a6db02afb9dab2")]
    public sealed partial class LookForPlayerAction : Action
    {
        [SerializeReference] public BlackboardVariable<EntityBehaviour> Agent;
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> OutsideAim;

        protected override Status OnStart()
        {
            AgentNavigationComponent navigation = Navigation?.Value;
            Transform outsideAim = null;
            int agentLayer = GameObject.layer;

            try
            {
                float2 origin = Agent.Value.Transform.WorldPosition;

                GameObject.layer = 2; // Ignore raycast

                for (int i = 0; i < 25; i++)
                {
                    float angle = i / 25f * math.PI2;
                    math.sincos(angle, out float x, out float y);

                    float2 direction = math.normalizesafe(new float2(x, y));
                    RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance: 20);

                    if (hit == false) continue;

                    if (hit.collider.TryGetComponent(out ITeamParticipantBehaviour _) == false ||
                        BotCombat.CanAttack(Agent.Value, hit.collider.transform) == false)
                    {
                        continue;
                    }

                    Transform player = hit.collider.transform;

                    if (navigation && navigation.CanTravelTo(((float3)player.position).xy) == false)
                    {
                        if (outsideAim == false) outsideAim = player;
                        continue;
                    }

                    OutsideAim.Value = outsideAim;
                    Target.Value = player;
                    return Status.Success;
                }
            }
            finally
            {
                GameObject.layer = agentLayer;
            }

            OutsideAim.Value = outsideAim;
            return Status.Failure;
        }
    }
}
