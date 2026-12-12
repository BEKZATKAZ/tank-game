using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Start Pursuit Timeout",
        story: "Track hidden [Target] until [Deadline]",
        category: "Action/Bot",
        id: "c9ce31d4ea509b09e1cabc8d4de4d3d2")]
    public sealed partial class StartPursuitTimeoutAction : Action
    {
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> HiddenTarget;
        [SerializeReference] public BlackboardVariable<float> Deadline;
        [SerializeReference] public BlackboardVariable<float> Duration;

        protected override Status OnStart()
        {
            if (HiddenTarget.Value != Target.Value)
            {
                HiddenTarget.Value = Target.Value;
                Deadline.Value = Time.time + Duration.Value;
            }

            return Status.Success;
        }
    }
}
