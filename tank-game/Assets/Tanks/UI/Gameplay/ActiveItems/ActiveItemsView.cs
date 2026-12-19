using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.ActiveItems
{
    public sealed class ActiveItemsView : ViewBase<ActiveItemsViewModel>
    {
        private Label _header;
        private VisualElement _container;
        private VisualElement _slotsContainer;
        private List<ActiveItemSlot> _slots;

        protected override VisualElement GetRootElement() => _container;

        protected override void Initialize(VisualElement root)
        {
            _container = root.Q("ActiveItemsContainer");
            _header = _container.Q<Label>("ActiveItemsHeader");
            _slotsContainer = _container.Q("Slots");
            _slots = _slotsContainer.Query<ActiveItemSlot>().ToList();
        }

        protected override void Bind(ActiveItemsViewModel viewModel)
        {
            viewModel.Tick(Time.time);
            viewModel.Slots.Bind(UpdateSlots);
            viewModel.CooldownUseFailed += PlayCooldownFailure;
        }

        protected override void Unbind(ActiveItemsViewModel viewModel)
        {
            viewModel.Slots.Unbind(UpdateSlots);
            viewModel.CooldownUseFailed -= PlayCooldownFailure;
            UpdateSlots(Array.Empty<ActiveItemSlotState>());
        }

        protected override void Update()
        {
            base.Update();
            ViewModel?.Tick(Time.time);
        }

        private void PlayCooldownFailure(int index) =>
            _slots[index].PlayCooldownFailure();

        private void UpdateSlots(IReadOnlyList<ActiveItemSlotState> states)
        {
            while (_slots.Count < states.Count)
            {
                ActiveItemSlot slot = new ActiveItemSlot();

                _slotsContainer.Add(slot);
                _slots.Add(slot);
            }

            _header.style.display = states.Count == 0
                ? DisplayStyle.None
                : DisplayStyle.Flex;

            for (int i = 0; i < _slots.Count; i++)
            {
                ActiveItemSlot slot = _slots[i];
                bool visible = i < states.Count;
                ActiveItemSlotState state = visible ? states[i] : default;

                slot.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
                slot.SlotNumber = i + 1;
                slot.Icon = state.Icon;
                slot.RemainingTime = state.Seconds;
                slot.EnableInClassList("active-item--selected", state.Selected);
            }
        }
    }
}
