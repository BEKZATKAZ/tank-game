using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Deadline Elapsed",
        story: "[Deadline] has elapsed",
        category: "Conditions/Bot",
        id: "4a546f0015f5e9c0f8237015792a6489")]
    public sealed partial class DeadlineElapsedCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<float> Deadline;

        public override bool IsTrue() => Time.time >= Deadline.Value;
    }
}
