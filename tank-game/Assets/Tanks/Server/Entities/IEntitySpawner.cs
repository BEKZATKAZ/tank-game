using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Unity.Mathematics;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.Server.Entities
{
    public interface IEntitySpawner
    {
        SpawnableEntity Spawn(
            SpawnableEntity prefab, IEntityBehaviour from = null,
            float2 position = default, Angle rotation = default);
    }

    public sealed class EntitySpawner : IEntitySpawner
    {
        public EntitySpawner(IObjectResolver container)
        {
            _container = container;
        }

        private readonly IObjectResolver _container;

        public SpawnableEntity Spawn(
            SpawnableEntity prefab, IEntityBehaviour from = null,
            float2 position = default, Angle rotation = default)
        {
            SpawnableEntity instance = Object
                .Instantiate(prefab, new Vector2(-999, -999), Quaternion.identity);

            instance.Transform.WorldPosition = position;
            instance.Transform.WorldRotation = rotation;

            _container.InjectGameObject(instance.gameObject);

            instance.NetworkObject.Spawn(destroyWithScene: true);
            instance.SetSpawner(from?.Id ?? default);

            return instance;
        }
    }
}
