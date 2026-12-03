using Tanks.Shared.Entities;
using UnityEngine;

namespace Tanks.Shared.Items.Data.ActiveDetails
{
    public interface IEntityPrefabDetails : IActiveItemDetails
    {
        SpawnableEntity Prefab { get; }
    }

    [CreateAssetMenu(
        fileName = "EntityPrefabDetails",
        menuName = "Scriptable Objects/Items/Active/Entity Prefab Details")]
    public sealed class EntityPrefabDetails : ActiveItemDetailsBase, IEntityPrefabDetails
    {
        [SerializeField] private SpawnableEntity _prefab;

        public SpawnableEntity Prefab => _prefab;
    }
}
