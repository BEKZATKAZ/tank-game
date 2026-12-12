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
        name: "Resolve Aim Target",
        story: "[Agent] chooses [AimTarget] for [Target]",
        category: "Action/Bot",
        id: "bdd3165eafa7009441531b01810be35e")]
    public sealed partial class ResolveAimTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<EntityBehaviour> Agent;
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> OutsideAim;
        [SerializeReference] public BlackboardVariable<Transform> AimTarget;

        protected override Status OnStart()
        {
            AgentNavigationComponent mover = Navigation?.Value;
            Transform aim = mover ? mover.Combat.FindAim(Agent.Value, Target.Value) : null;
            AimTarget.Value = aim ? aim : OutsideAim.Value;
            return Status.Success;
        }
    }
}
