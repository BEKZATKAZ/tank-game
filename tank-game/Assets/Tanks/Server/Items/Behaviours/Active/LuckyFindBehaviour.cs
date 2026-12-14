using System.Linq;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("lucky-find")]
    public sealed class LuckyFindBehaviour : ActiveItemBehaviourBase
    {
        public LuckyFindBehaviour(IItemDatabase items, IPickupSpawnBehaviour spawner)
        {
            _items = items;
            _spawner = spawner;
        }

        private readonly IItemDatabase _items;
        private readonly IPickupSpawnBehaviour _spawner;

        public override void OnActiveUse()
        {
            IItemConfig[] items = _items.Items.ToArray();
            float2 position = Owner.Transform.WorldPosition;
            float2 offset = Owner.Transform.Right * Config.GetStat("radius").Value;

            if (items.Length == 0) return;

            if (Physics2D.Raycast(position, offset, math.length(offset), 1))
            {
                position += offset;
            }

            _spawner.SpawnEveryoneRpc(new PickupSpawned
            {
                ItemId = items[UnityEngine.Random.Range(0, items.Length)].Identifier,
                WorldPosition = position
            });
        }
    }
}
