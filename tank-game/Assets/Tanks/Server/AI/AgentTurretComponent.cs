using Tanks.Shared.Adapters;
using Tanks.Shared.Driving;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI
{
    [RequireComponent(typeof(TankTurretBehaviour))]
    public sealed class AgentTurretComponent : MonoBehaviour
    {
        public ITransform Transform => _turret.Transform;

        private ITankTurretBehaviour _turret;
        private float2 _direction = new float2(1, 0);

        public void RequestDirection(float2 direction)
        {
            _direction = direction;
        }

        private void Awake()
        {
            _turret = GetComponent<TankTurretBehaviour>();
        }

        private void FixedUpdate()
        {
            _turret.Tick(_direction, Time.fixedDeltaTime);
        }
    }
}
