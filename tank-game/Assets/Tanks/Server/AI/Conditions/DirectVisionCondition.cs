using System;
using Tanks.Shared.Entities;
using Unity.Behavior;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, Unity.Properties.GeneratePropertyBag]
    [Condition(
        name: "DirectVision",
        story: "[Agent] directly sees [Target]",
        category: "Conditions",
        id: "c0a169daef7b1c00a01552a10a66c33d")]
    public partial class DirectVisionCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<EntityBehaviour> Agent;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        public override bool IsTrue()
        {
            if (Agent is null || Target is null) return false;
            if (Agent.Value == false || Target.Value == false) return false;

            return TargetPerception.CanSee(GameObject, Target.Value);
        }

    }
}
