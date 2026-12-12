using Tanks.Server.Items.Pickups;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace Tanks.Server.AI
{
    public sealed class BotPickupSelector
    {
        public BotPickupSelector(IPickupSpawnBehaviour pickups, IItemDatabase items)
        {
            _pickups = pickups;
            _items = items;
        }

        private readonly IPickupSpawnBehaviour _pickups;
        private readonly IItemDatabase _items;

        private const float PICKUP_RADIUS = 12;
        private const float UNSTABLE_CHANCE = 0.4f;

        private PickupBehaviour _pickup;
        private PickupId _pickupId;

        public bool HasPickup => _pickup;

        public void Clear() => _pickup = null;

        public bool TrySelect(
            AgentNavigationComponent navigation, EntityBehaviour agent, out Transform target)
        {
            target = null;
            IItemOwnerBehaviour owner = agent.GetBehaviour<IItemOwnerBehaviour>();
            if (_pickups is null || _items is null ||
                owner is null)
            {
                _pickup = null;
                return false;
            }

            if (_pickup && _pickup.gameObject.activeInHierarchy &&
                _pickupId.Equals(_pickup.PickupId) &&
                navigation.CanTravelTo(_pickup.Transform.WorldPosition) &&
                PickupArea.CanPickUp(owner, _items.Get(_pickup.ItemId)))
            {
                target = _pickup.transform;
                return true;
            }

            _pickup = null;
            float closest = PICKUP_RADIUS * PICKUP_RADIUS;
            float2 origin = agent.Transform.WorldPosition;
            uint bot = unchecked((uint)agent.gameObject.GetEntityId().GetHashCode());

            foreach (IPickupBehaviour entry in _pickups.GetActivePickups())
            {
                if (entry is not PickupBehaviour pickup || pickup == false ||
                    pickup.gameObject.activeInHierarchy == false ||
                    navigation.CanTravelTo(pickup.Transform.WorldPosition) == false) continue;

                float distance = math.distancesq(origin, pickup.Transform.WorldPosition);
                if (distance > closest || (distance == closest && _pickup)) continue;

                IItemConfig item = _items.Get(pickup.ItemId);
                if (PickupArea.CanPickUp(owner, item) == false) continue;
                if (item.Tier == ItemTier.Unstable &&
                    AcceptsUnstable(bot, pickup.PickupId) == false) continue;

                closest = distance;
                _pickup = pickup;
            }

            if (_pickup == false) return false;

            _pickupId = _pickup.PickupId;
            target = _pickup.transform;
            return true;
        }

        private static bool AcceptsUnstable(uint bot, PickupId pickup)
        {
            uint seed = math.hash(new uint2(bot, pickup.Value));
            Random random = Random.CreateFromIndex(seed == uint.MaxValue ? 0 : seed);
            return random.NextFloat() < UNSTABLE_CHANCE;
        }
    }
}
