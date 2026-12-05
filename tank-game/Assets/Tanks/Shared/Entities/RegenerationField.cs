using Tanks.Shared.Entities.Health;
using Unity.Mathematics;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Entities
{
    public sealed class RegenerationField : NetworkBehaviourExtended
    {
        [SerializeField, Min(1)] private byte _healAmount = 5;
        [SerializeField, Min(1)] private byte _radius = 5;
        [SerializeField, Min(1)] private byte _durationSeconds = 12;

        private IEntityService _entityService;
        private IDamageService _damageService;
        private float _remaining;

        [Inject]
        public void Construct(IEntityService entityService, IDamageService damageService)
        {
            _entityService = entityService;
            _damageService = damageService;
            _remaining = _durationSeconds;
        }

        public override void OnTick(int tick, float tickDelta)
        {
            if (IsServer == false) return;

            _remaining -= tickDelta;

            // 3 seconds for a fade out animation
            while (_remaining > 3 && tick % 20 == 0)
            {
                HealEntities();
            }

            if (_remaining <= 0 && IsSpawned) NetworkObject.Despawn();
        }

        private void HealEntities()
        {
            float2 center = Transform.WorldPosition;

            foreach (IEntityBehaviour entity in _entityService.GetAllEntities())
            {
                if (entity.IsValid == false) continue;
                if (math.distance(center, entity.Transform.WorldPosition) > _radius) continue;

                _damageService.Heal(_healAmount, entity);
            }
        }
    }
}
