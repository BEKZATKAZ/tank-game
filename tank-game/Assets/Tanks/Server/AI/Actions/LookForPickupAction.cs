using System;
using Tanks.Shared.Entities;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Look For Pickup",
        story: "[Agent] searches for a [Target] pickup",
        category: "Action/Bot",
        id: "eaa5aa2fb4b3d5b16483c13ee804d938")]
    public sealed partial class LookForPickupAction : Action
    {
        [SerializeReference] public BlackboardVariable<EntityBehaviour> Agent;
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        protected override Status OnStart()
        {
            AgentNavigationComponent mover = Navigation?.Value;

            if (mover == false || mover.Pickups is null ||
                mover.Pickups.TrySelect(mover, Agent.Value, out Transform pickup) == false)
            {
                return Status.Failure;
            }

            Target.Value = pickup;
            return Status.Success;
        }
    }
}
