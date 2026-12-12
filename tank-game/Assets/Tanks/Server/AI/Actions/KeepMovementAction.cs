using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Keep Movement",
        story: "Continue the current route",
        category: "Action/Bot",
        id: "e47c5ec91ac4d4391f82f97951a01c69")]
    public sealed partial class KeepMovementAction : Action
    {
        protected override Status OnStart() => Status.Success;
    }
}
