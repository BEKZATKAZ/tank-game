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
        [Inject] private readonly IEntityService _entityService;

        public IEntityBehaviour SpawnedBy { get; private set; }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        public void InitializeEveryoneRpc(EntityId spawnedBy)
        {
            if (IsServer == false)
            {
                // ? I really don't like this solution though
                LifetimeScope scope = LifetimeScope.Find<GameplayScope>();
                scope.Container.InjectGameObject(gameObject);
            }

            SpawnedBy = _entityService.GetById(spawnedBy);
        }
    }
}
