using System;
using System.Collections.Generic;
using Tanks.Shared.Entities;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;

namespace Tanks.Shared.Items
{
    public struct ItemPickedUp
    {
        public int? ActiveSlot;
        public IItemOwnerBehaviour Owner;
        public IItemConfig ItemConfig;
        public ItemIdentifier ItemId;
        public PickupId PickupId;
    }

    public struct ItemRemoved
    {
        public IItemOwnerBehaviour Owner;
        public IItemConfig ItemConfig;
        public ItemIdentifier ItemId;
    }

    public interface IItemOwnerBehaviour : INetworkBehaviourExtended
    {
        event Action<ItemPickedUp> PickedUp;

        IEnumerable<ItemIdentifier> Items { get; }
        IEntityBehaviour Entity { get; }

        IEnumerable<ItemBehaviourBase> GetAllBehaviours();
        IEnumerable<ItemBehaviourBase> GetBehavioursOf(ItemIdentifier id);
        int GetInstanceCountOf(in ItemIdentifier id);
        void PickupItem(IItemConfig item, in PickupId pickupId);
        void RemoveItem(IItemConfig item);
    }
}
