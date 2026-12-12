using System;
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
        name: "MoveToTarget",
        story: "[Agent] moves to [Target]",
        category: "Action/Navigation",
        id: "9d24f6e54ccde03b91fa7c03e1c0c062")]
    public partial class MoveToTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Agent;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        protected override Status OnStart()
        {
            AgentNavigationComponent mover = Agent?.Value;
            Transform target = Target?.Value;

            if (mover == false || target == false) return Status.Failure;

            float2 position = ((float3)target.position).xy;
            mover.SetDestination(
                position, target.TryGetComponent(out PickupBehaviour _), mover.Travel);

            return Status.Success;
        }
    }
}
