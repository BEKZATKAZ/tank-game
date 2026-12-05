using Tanks.Utils;

namespace Tanks.Shared.Items.Active
{
    public interface IActiveItemOwnerBehaviour : INetworkBehaviourExtended
    {
        IItemOwnerBehaviour ItemOwner { get; }
        IReadOnlyBindableProperty<ActiveItemEntry[]> ActiveItems { get; }
        int SlotCount { get; }
        int SelectedItemIndex { get; }

        void SelectItem(int index);
        void DropSelectedItem();
        bool RequestUsingSelectedAsClient();
    }
}
