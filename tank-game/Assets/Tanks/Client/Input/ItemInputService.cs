using Tanks.Client.Input.Bindings;
using Tanks.Shared.Input;

namespace Tanks.Client.Input
{
    public sealed class ItemInputService : InputServiceBase<ItemInput>
    {
        public ItemInputService(IControlBindingService bindings) : base(bindings)
        {
        }

        public override ItemInput Read()
        {
            if (IsEnabled == false) return default;

            Controls.ItemsActions actions = Controls.Items;

            int indexOffset = 0;
            int? index = null;

            if (actions.PreviousSlot.WasPressedThisFrame()) indexOffset = -1;
            if (actions.NextSlot.WasPressedThisFrame()) indexOffset = 1;

            if (actions.Slot1.WasPressedThisFrame()) index = 0;
            if (actions.Slot2.WasPressedThisFrame()) index = 1;
            if (actions.Slot3.WasPressedThisFrame()) index = 2;

            return new ItemInput
            {
                SelectionIndex = index,
                SelectionIndexOffset = indexOffset,

                WasUsePressed = actions.Use.WasPressedThisFrame(),
                WasDropPressed = actions.Drop.WasPressedThisFrame()
            };
        }
    }
}
