using System;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Retreat",
        story: "[Navigation] retreats from [AimTarget]",
        category: "Action/Bot",
        id: "35c8c47ffdfe49bb172cd8eac49bdb9b")]
    public sealed partial class RetreatAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> AimTarget;

        protected override Status OnStart()
        {
            AgentNavigationComponent mover = Navigation.Value;
            float2 threat = ((float3)AimTarget.Value.position).xy;

            if (mover.Combat.TryFindRetreat(mover, threat, out float2 destination) == false)
            {
                return Status.Failure;
            }

            mover.SetDestination(destination, true, mover.Travel);
            return Status.Success;
        }
    }
}
