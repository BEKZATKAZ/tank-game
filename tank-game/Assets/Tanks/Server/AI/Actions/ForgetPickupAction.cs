using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Forget Pickup",
        story: "[Navigation] forgets its pickup",
        category: "Action/Bot",
        id: "497be08d7ca5df26a15917a940059ed7")]
    public sealed partial class ForgetPickupAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;

        protected override Status OnStart()
        {
            Navigation.Value.Pickups?.Clear();
            return Status.Success;
        }
    }
}
