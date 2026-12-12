using System;
using Tanks.Shared.Items.Pickups;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Target Is Pickup",
        story: "[Target] is a pickup",
        category: "Conditions/Bot",
        id: "5b7f463859593fef5401afc6b69dfe11")]
    public sealed partial class TargetIsPickupCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<Transform> Target;

        public override bool IsTrue()
        {
            Transform target = Target?.Value;
            return target && target.TryGetComponent(out PickupBehaviour _);
        }
    }
}
