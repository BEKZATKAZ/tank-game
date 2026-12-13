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
        name: "TurnTurretRandomly",
        story: "[Turret] turns in a random direction within [FromSeconds] to [ToSeconds] seconds",
        category: "Action/Navigation",
        id: "464f5aaf1164147adbbbc444866de1b5")]
    public partial class TurnTurretRandomlyAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentTurretComponent> Turret;
        [SerializeReference] public BlackboardVariable<float> FromSeconds;
        [SerializeReference] public BlackboardVariable<float> ToSeconds;

        private float _nextTurn;

        protected override Status OnStart()
        {
            if (Turret is null || Turret.Value == false) return Status.Failure;
            if (Time.time < _nextTurn) return Status.Success;

            float from = FromSeconds?.Value ?? 0;
            float to = ToSeconds?.Value ?? 0;

            _nextTurn = Time.time + UnityEngine.Random.Range(from, to);
            float angle = UnityEngine.Random.Range(0, math.PI2);
            math.sincos(angle, out float x, out float y);

            Turret.Value.RequestDirection(math.normalizesafe(new float2(x, y)));
            return Status.Success;
        }
    }
}
