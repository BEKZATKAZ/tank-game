using Tanks.Server.Entities;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data.ActiveDetails;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.Active
{
    public abstract class DeployableItemBehaviourBase : ActiveItemBehaviourBase
    {
        protected DeployableItemBehaviourBase(IEntitySpawner spawner)
        {
            _spawner = spawner;
        }

        protected SpawnableEntity Instance { get; private set; }
        protected SpawnableEntity Prefab => Config.ActiveConfig
            .GetDetails<DeployableItemDetails>().Prefab;

        private readonly IEntitySpawner _spawner;

        public override void OnDestroy()
        {
            KillSpawned();
        }

        protected void Spawn(float2 position)
        {
            KillSpawned();

            Instance = _spawner.Spawn(Prefab, Owner.Entity, position);
        }

        protected float2 GetAdjacentPosition(float distance)
        {
            float2 position = Owner.Transform.WorldPosition;
            float2 right = Owner.Transform.Right;

            Vector2 origin = new Vector2(position.x, position.y);
            Vector2 direction = new Vector2(right.x, right.y);

            if (Physics2D.Raycast(origin, direction, distance, 1).collider)
            {
                return position - right * distance;
            }

            return position + right * distance;
        }

        protected void KillSpawned()
        {
            if (Instance && Instance.TryGetComponent(out IHealthBehaviour health))
            {
                health.Require<IAuthoritativeHealth>().Damage(int.MaxValue);
            }

            Instance = null;
        }
    }
}
