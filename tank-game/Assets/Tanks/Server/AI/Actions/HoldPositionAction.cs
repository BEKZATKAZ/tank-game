using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Hold Position",
        story: "[Navigation] holds position",
        category: "Action/Bot",
        id: "eb0f56c9aaf08cc102b1bf87c0c53556")]
    public sealed partial class HoldPositionAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;

        protected override Status OnStart()
        {
            Navigation.Value.HoldPosition();
            return Status.Success;
        }
    }
}
