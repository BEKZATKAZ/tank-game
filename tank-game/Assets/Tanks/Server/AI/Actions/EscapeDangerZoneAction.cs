using System;
using Tanks.Shared.Weapons;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Escape Danger Zone",
        story: "[Agent] escapes the danger zone",
        category: "Action/Navigation",
        id: "7d4706b6a2054c72851f93de7b1c83ec")]
    public sealed partial class EscapeDangerZoneAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Agent;
        [SerializeReference] public BlackboardVariable<WeaponHolderBehaviour> WeaponHolder;

        protected override Status OnStart()
        {
            if (Agent is null || Agent.Value == false || Agent.Value.Escape is null)
            {
                return Status.Failure;
            }

            if (WeaponHolder is not null && WeaponHolder.Value)
            {
                float delta = Time.deltaTime * WeaponHolder.Value.GetDeltaMultiplier();
                WeaponHolder.Value.WeaponTick(delta, isHoldingDown: false, id: default);
            }

            Agent.Value.SetDestination(default, planner: Agent.Value.Escape);
            return Status.Success;
        }
    }
}
