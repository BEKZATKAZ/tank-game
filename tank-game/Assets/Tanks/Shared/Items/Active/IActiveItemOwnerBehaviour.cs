using System;
using Tanks.Shared.Items.Data;
using Tanks.Utils;

namespace Tanks.Shared.Items.Active
{
    public struct ActiveItemUsed
    {
        public IActiveItemOwnerBehaviour Owner;
        public IItemConfig Config;
        public ItemIdentifier ItemId;
    }

    public struct ActiveItemDropped
    {
        public IActiveItemOwnerBehaviour Owner;
        public IItemConfig Config;
        public ItemIdentifier ItemId;
    }

    public interface IActiveItemOwnerBehaviour : INetworkBehaviourExtended
    {
        event Action<ActiveItemUsed> ItemUsed;
        event Action<ActiveItemDropped> ItemDropped;

        IItemOwnerBehaviour ItemOwner { get; }
        IReadOnlyBindableProperty<ActiveItemEntry[]> ActiveItems { get; }
        int SlotCount { get; }
        int SelectedItemIndex { get; }

        void SelectItem(int index);
        void DropSelectedItem();
        bool RequestUsingSelectedAsClient();
    }
}
