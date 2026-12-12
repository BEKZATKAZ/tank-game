using Tanks.Shared.Bootstrap;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using Unity.Netcode;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.Shared.Entities
{
    [RequireComponent(typeof(EntityBehaviour))]
    public sealed class SpawnableEntity :
        NetworkBehaviourExtended,
        IMessageHandler<TilemapGenerated>
    {
        public IEntityBehaviour SpawnedBy => _entityService?.GetById(_spawnedById.Value);
        public IEntityBehaviour Entity { get; private set; }

        private readonly NetworkVariable<EntityId> _spawnedById = new();
        private IEntityService _entityService;
        private IMessageBus _bus;

        [Inject]
        public void Construct(IEntityService entityService, IMessageBus bus)
        {
            _entityService = entityService;
            _bus = bus;
            _bus.RegisterHandler<TilemapGenerated>(this);
        }

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            if (IsServer && IsSpawned) NetworkObject.Despawn(destroy: true);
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

            Entity = GetComponent<EntityBehaviour>();
            base.OnNetworkSpawn();
        }
    }
}
