using System;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "TurnTurret",
        story: "[Turret] turns towards [Target]",
        category: "Action/Navigation",
        id: "dd6d59294582361621ec8ef004c2a6a1")]
    public partial class TurnTurretAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentTurretComponent> Turret;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        protected override Status OnStart()
        {
            AgentTurretComponent turret = Turret?.Value;
            Transform target = Target?.Value;

            if (turret == false || target == false) return Status.Failure;

            float2 turretPosition = turret.Transform.WorldPosition;
            float2 targetPosition = ((float3)target.position).xy;
            float2 direction = math.normalizesafe(targetPosition - turretPosition);

            turret.RequestDirection(direction);
            return Status.Success;
        }
    }
}
