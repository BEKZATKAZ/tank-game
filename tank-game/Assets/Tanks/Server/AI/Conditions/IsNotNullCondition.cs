using System;
using Unity.Behavior;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, Unity.Properties.GeneratePropertyBag]
    [Condition(
        name: "IsNotNull",
        story: "[Value] is not null",
        category: "Variable Conditions",
        id: "ac2a7a46c661c188fb68b8f25c784fbe")]
    public partial class IsNotNullCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<MonoBehaviour> Value;

        public override bool IsTrue()
        {
            return Value is not null && Value.Value;
        }
    }
}
