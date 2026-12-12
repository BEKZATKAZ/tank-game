using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Flag Set",
        story: "[Flag] is set",
        category: "Conditions/Bot",
        id: "56a3683fceb4db6629a37f0eaac22c01")]
    public sealed partial class FlagSetCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<bool> Flag;

        public override bool IsTrue() => Flag.Value;
    }
}
