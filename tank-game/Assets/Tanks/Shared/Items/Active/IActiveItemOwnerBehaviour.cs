using Tanks.Shared.Items.Data;
using Tanks.Utils;

namespace Tanks.Shared.Items.Active
{
    public interface IActiveItemOwnerBehaviour : INetworkBehaviourExtended
    {
        IReadOnlyBindableProperty<ActiveItemEntry[]> ActiveItems { get; }
        int SlotCount { get; }
        int SelectedItemIndex { get; }

        void OverrideItem(int index, IItemConfig item);
        void SelectItem(int index);
        bool RequestUsingSelectedAsClient();
    }
}
