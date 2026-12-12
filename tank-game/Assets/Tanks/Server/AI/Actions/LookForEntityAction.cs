using System;
using System.Buffers;
using Tanks.Shared.Entities;
using Tanks.Shared.Items.Pickups;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Look For Entity",
        story: "[Agent] searches for nearby [Target]",
        category: "Action/Bot",
        id: "26e2a846a52add62a559a60a580693d1")]
    public sealed partial class LookForEntityAction : Action
    {
        [SerializeReference] public BlackboardVariable<EntityBehaviour> Agent;
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> LostTarget;

        protected override Status OnStart()
        {
            AgentNavigationComponent navigation = Navigation?.Value;
            Transform current = Target.Value;

            if (TargetPerception.IsAvailable(current) == false ||
                current.TryGetComponent(out PickupBehaviour _) ||
                (navigation && navigation.CanTravelTo(((float3)current.position).xy) == false))
            {
                current = null;
            }

            Collider2D[] colliders = ArrayPool<Collider2D>.Shared.Rent(256);

            try
            {
                ContactFilter2D filter = new ContactFilter2D
                {
                    useLayerMask = true,
                    layerMask = 1 << 3, // Entity layer
                    useTriggers = false
                };

                float2 origin = Agent.Value.Transform.WorldPosition;
                int count = Physics2D.OverlapCircle(origin, radius: 25, filter, colliders);

                Transform closest = current;

                float closestDistance = current
                    ? math.distancesq(origin, ((float3)current.position).xy)
                    : float.PositiveInfinity;

                for (int i = 0; i < count; i++)
                {
                    Collider2D collider = colliders[i];

                    if (collider.gameObject == GameObject || collider.transform == current)
                    {
                        continue;
                    }

                    if (collider.TryGetComponent(out EntityBehaviour other) == false) continue;

                    if (BotCombat.CanAttack(Agent.Value, other.transform) == false) continue;

                    if (TargetPerception.IsAvailable(other.transform) == false) continue;

                    if (navigation && navigation.CanTravelTo(other.Transform.WorldPosition) == false)
                    {
                        continue;
                    }

                    float distance = math.distancesq(
                        origin, other.Transform.WorldPosition);

                    if (distance >= closestDistance) continue;

                    if (LostTarget.Value && other.transform == LostTarget.Value &&
                        TargetPerception.CanSee(GameObject, LostTarget.Value) == false)
                    {
                        continue;
                    }

                    closestDistance = distance;
                    closest = other.transform;
                }

                // Only the timeout condition can release a valid hidden target.

                if (current && closest != current &&
                    TargetPerception.CanSee(GameObject, current) == false)
                {
                    closest = current;
                }

                Target.Value = closest;
            }
            finally
            {
                ArrayPool<Collider2D>.Shared.Return(colliders);
            }

            return Status.Success;
        }
    }
}
