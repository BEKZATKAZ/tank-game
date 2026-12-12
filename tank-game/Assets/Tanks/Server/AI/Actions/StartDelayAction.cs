using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Start Delay",
        story: "Set [Deadline] from [Duration]",
        category: "Action/Bot",
        id: "927912f0c140c2c17a658e87d4aa1415")]
    public sealed partial class StartDelayAction : Action
    {
        [SerializeReference] public BlackboardVariable<float> Deadline;
        [SerializeReference] public BlackboardVariable<float> Duration;

        protected override Status OnStart()
        {
            Deadline.Value = Time.time + Duration.Value;
            return Status.Success;
        }
    }
}
