using Tanks.Shared.Bootstrap;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.Shared.Entities
{
    [RequireComponent(typeof(EntityBehaviour))]
    public sealed class SpawnableEntity : NetworkBehaviourExtended
    {
        public IEntityBehaviour SpawnedBy => _entityService?.GetById(_spawnedById.Value);

        private readonly NetworkVariable<EntityId> _spawnedById = new();
        private IEntityService _entityService;

        [Inject]
        public void Construct(IEntityService entityService)
        {
            _entityService = entityService;
        }

        public void SetSpawner(EntityId spawnedBy)
        {
            _spawnedById.Value = spawnedBy;
        }

        public override void OnNetworkSpawn()
        {
            if (_entityService is null)
            {
                LifetimeScope scope = LifetimeScope.Find<GameplayScope>();
                scope.Container.InjectGameObject(gameObject);
            }

            base.OnNetworkSpawn();
        }
    }
}
