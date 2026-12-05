using Tanks.Shared.Entities;
using UnityEngine;

namespace Tanks.Shared.Items.Data.ActiveDetails
{
    public sealed class DeployableItemDetails : ActiveItemDetailsBase
    {
        [SerializeField] private SpawnableEntity _prefab;

        public SpawnableEntity Prefab => _prefab;
    }
}
