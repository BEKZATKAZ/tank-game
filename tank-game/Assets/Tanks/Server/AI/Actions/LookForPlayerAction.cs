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
        story: "[Agent] searches for [Target] within [Range] using [RayCount] rays",
        category: "Action/Bot",
        id: "3b6e8c355b3025e4c0a6db02afb9dab2")]
    public sealed partial class LookForPlayerAction : Action
    {
        [SerializeReference] public BlackboardVariable<EntityBehaviour> Agent;
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> OutsideAim;
        [SerializeReference] public BlackboardVariable<bool> KeepKnownTarget;

        [SerializeReference]
        public BlackboardVariable<float> Range =
            new BlackboardVariable<float> { Value = DEFAULT_RANGE };

        [SerializeReference]
        public BlackboardVariable<int> RayCount =
            new BlackboardVariable<int> { Value = DEFAULT_RAY_COUNT };

        private const float DEFAULT_RANGE = 20;
        private const int DEFAULT_RAY_COUNT = 25;

        protected override Status OnStart() => FindPlayer(GameObject);

        private Status FindPlayer(GameObject agentObject)
        {
            float range = Range?.Value ?? DEFAULT_RANGE;
            int rayCount = RayCount?.Value ?? DEFAULT_RAY_COUNT;

            if (range <= 0 || rayCount <= 0)
            {
                OutsideAim.Value = null;
                return Status.Failure;
            }

            AgentNavigationComponent navigation = Navigation?.Value;
            Transform outsideAim = null;
            int agentLayer = agentObject.layer;

            try
            {
                float2 origin = Agent.Value.Transform.WorldPosition;

                agentObject.layer = 2; // Ignore raycast

                for (int i = 0; i < rayCount; i++)
                {
                    float angle = (float)i / rayCount * math.PI2;
                    math.sincos(angle, out float x, out float y);

                    float2 direction = math.normalizesafe(new float2(x, y));
                    RaycastHit2D hit = Physics2D.Raycast(origin, direction, distance: range);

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
                agentObject.layer = agentLayer;
            }

            OutsideAim.Value = outsideAim;

            if (KeepKnownTarget?.Value == true &&
                BotCombat.CanAttack(Agent.Value, Target.Value))
            {
                return Status.Success;
            }

            return Status.Failure;
        }
    }
}
