using Tanks.Client.Input;
using Tanks.Shared;
using Tanks.Shared.Items.Active;

namespace Tanks.Client.Items
{
    public sealed class ActiveItemUser : NetworkComponent<IActiveItemOwnerBehaviour>
    {
        public ActiveItemUser(IInputService<ItemInput> input)
        {
            _input = input;
        }

        private readonly IInputService<ItemInput> _input;

        protected override void OnUpdate(float deltaTime)
        {
            if (IsEnabled == false || Behaviour.IsOwner == false) return;

            ItemInput input = _input.Read();

            if (input.SelectionIndex.HasValue)
            {
                Behaviour.SelectItem(input.SelectionIndex.Value);
            }

            int count = Behaviour.SlotCount;

            if (input.SelectionIndexOffset != 0 && count > 0)
            {
                int offset = input.SelectionIndexOffset % count;
                int index = Behaviour.SelectedItemIndex + offset;

                Behaviour.SelectItem((index + count) % count);
            }

            if (input.WasUsePressed) Behaviour.RequestUsingSelectedAsClient();
            else if (input.WasDropPressed) Behaviour.DropSelectedItem();
        }
    }
}
