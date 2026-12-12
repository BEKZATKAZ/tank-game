using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Remember Target",
        story: "Remember [Target] as [PreviousTarget]",
        category: "Action/Bot",
        id: "c5664a70616f99ccfb87d70042526267")]
    public sealed partial class RememberTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> PreviousTarget;

        protected override Status OnStart()
        {
            PreviousTarget.Value = Target.Value;
            return Status.Success;
        }
    }
}
