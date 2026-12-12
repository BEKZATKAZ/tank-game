using System;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Target Available",
        story: "[Target] is available to [Navigation]",
        category: "Conditions/Bot",
        id: "2a9926c012d36a4d8356ab140ad07785")]
    public sealed partial class TargetAvailableCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        public override bool IsTrue()
        {
            Transform target = Target?.Value;
            AgentNavigationComponent mover = Navigation?.Value;
            return TargetPerception.IsAvailable(target) &&
                (mover == false || mover.CanTravelTo(((float3)target.position).xy));
        }
    }
}
