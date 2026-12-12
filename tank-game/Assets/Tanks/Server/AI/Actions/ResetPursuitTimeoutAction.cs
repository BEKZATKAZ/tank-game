using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Reset Pursuit Timeout",
        story: "Reset the timer for [HiddenTarget]",
        category: "Action/Bot",
        id: "cbf4fab8a9cb6daa0949c8b1469ec6ec")]
    public sealed partial class ResetPursuitTimeoutAction : Action
    {
        [SerializeReference] public BlackboardVariable<Transform> HiddenTarget;
        [SerializeReference] public BlackboardVariable<float> Deadline;

        protected override Status OnStart()
        {
            HiddenTarget.Value = null;
            Deadline.Value = 0;
            return Status.Success;
        }
    }
}
