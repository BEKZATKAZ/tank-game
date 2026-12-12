using Tanks.Shared;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Stats;
using Tanks.Utils;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Items.Pickups
{
    public sealed class PickupArea : NetworkComponent<IPickupBehaviour>
    {
        public PickupArea(IItemDatabase database)
        {
            _database = database;
        }

        private readonly IItemDatabase _database;

        private bool TryPickUpInArea()
        {
            float2 origin = Transform.WorldPosition;

            using TemporaryArrayResult<Collider2D> buffer = new(8);

            int count = Physics2D.OverlapCircle(origin, radius: 0.1f, new ContactFilter2D
            {
                useTriggers = false,
                layerMask = 1 << 3
            }, buffer.Value.Array);

            for (int i = 0; i < count; i++)
            {
                if (buffer[i].TryGetComponent(out IItemOwnerBehaviour owner) == false)
                {
                    continue;
                }

                if (PickUp(owner, Behaviour.ItemId, Behaviour.PickupId)) return true;
            }

            return false;
        }

        public bool PickUp(
            IItemOwnerBehaviour owner, in ItemIdentifier itemId, in PickupId pickupId)
        {
            IItemConfig config = _database.Get(itemId);

            if (CanPickUp(owner, config) == false) return false;

            IStatOwnerBehaviour statOwner = owner.GetBehaviour<IStatOwnerBehaviour>();
            owner.PickupItem(config, pickupId);

            foreach ((StatType type, PlayerStat stat) in config.PlayerStats)
            {
                statOwner.AddStat(type, stat.ValueType, stat.Value, stat.Duration);
            }

            return true;
        }

        public static bool CanPickUp(IItemOwnerBehaviour owner, IItemConfig config)
        {
            return owner is not null && (config.Category != ItemCategory.Active ||
                CanPickUpActive(owner, config.Identifier));
        }

        private static bool CanPickUpActive(
            IItemOwnerBehaviour owner, in ItemIdentifier itemId)
        {
            ActiveItemEntry[] slots = owner.GetBehaviour<IActiveItemOwnerBehaviour>()
                ?.ActiveItems?.Value;

            if (slots is null) return false;
            bool hasEmptySlot = false;

            foreach (ActiveItemEntry slot in slots)
            {
                if (slot.Config?.Identifier == itemId) return false;
                hasEmptySlot |= slot.Config is null;
            }

            return hasEmptySlot;
        }

        protected override void OnTick(int tick, float tickDelta)
        {
            if (TryPickUpInArea()) Behaviour.DespawnEveryoneRpc();
        }
    }
}
