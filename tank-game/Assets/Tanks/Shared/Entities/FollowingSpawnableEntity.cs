using UnityEngine;

namespace Tanks.Shared.Entities
{
    [RequireComponent(typeof(SpawnableEntity))]
    public sealed class FollowingSpawnableEntity : NetworkBehaviourExtended
    {
        private SpawnableEntity _entity;

        protected override void OnInitialize()
        {
            _entity = GetComponent<SpawnableEntity>();
        }

        protected override void LateUpdate()
        {
            base.LateUpdate();

            if (IsServer || _entity == false) return;
            IEntityBehaviour owner = _entity.SpawnedBy;

            if (owner is { IsValid: true }) Transform.WorldPosition = owner.Transform.WorldPosition;
        }

        public override void OnLateTick(int tick, float tickDelta)
        {
            if (IsServer == false || _entity == false) return;

            IEntityBehaviour owner = _entity.SpawnedBy;

            if (owner is { IsValid: true }) Transform.WorldPosition = owner.Transform.WorldPosition;
        }
    }
}
