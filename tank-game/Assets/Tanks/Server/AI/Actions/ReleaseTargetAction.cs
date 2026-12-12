using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Release Target",
        story: "Release [Target]",
        category: "Action/Bot",
        id: "140d083dbc4a593a29f26d2e9ac6eecc")]
    public sealed partial class ReleaseTargetAction : Action
    {
        [SerializeReference] public BlackboardVariable<Transform> Target;

        protected override Status OnStart()
        {
            Target.Value = null;
            return Status.Success;
        }
    }
}
