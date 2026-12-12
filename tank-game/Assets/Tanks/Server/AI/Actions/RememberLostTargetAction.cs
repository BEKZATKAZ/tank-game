using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Remember Lost Target",
        story: "Remember [LostTarget] when pursuit ends",
        category: "Action/Bot",
        id: "b6da0e3842534daecc523c3ffc18a967")]
    public sealed partial class RememberLostTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<Transform> Target;
        [SerializeReference] public BlackboardVariable<Transform> PreviousTarget;
        [SerializeReference] public BlackboardVariable<Transform> LostTarget;

        protected override Status OnStart()
        {
            AgentNavigationComponent mover = Navigation?.Value;
            bool hasPickup = mover && mover.Pickups?.HasPickup == true;

            if (hasPickup == false && Target.Value == false &&
                TargetPerception.IsAvailable(PreviousTarget.Value))
            {
                LostTarget.Value = PreviousTarget.Value;
            }

            return Status.Success;
        }
    }
}
