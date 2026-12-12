using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Has Target",
        story: "[Target] exists",
        category: "Conditions/Bot",
        id: "002f2606ac164fc1db2f15edf63be911")]
    public sealed partial class HasTargetCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<Transform> Target;

        public override bool IsTrue() => Target?.Value;
    }
}
