using System;
using System.Collections.Generic;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Shared.Entities;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Messaging;
using Tanks.Utils;
using UnityEngine;

namespace Tanks.UI.Gameplay.ActiveItems
{
    public sealed class ActiveItemsViewModel :
        IViewModel, IMessageHandler<ActiveItemUseFailed>, IDisposable
    {
        public ActiveItemsViewModel(
            IClientEntityService entities, IClientItemDatabase items, IMessageBus bus)
        {
            _entities = entities;
            _items = items;
            _bus = bus;
            _bus.RegisterHandler<ActiveItemUseFailed>(this);
        }

        private readonly IClientEntityService _entities;
        private readonly IClientItemDatabase _items;
        private readonly IMessageBus _bus;
        private readonly List<ActiveItemSlotState> _current =
            new List<ActiveItemSlotState>();

        private readonly BindableProperty<IReadOnlyList<ActiveItemSlotState>> _slots =
            new BindableProperty<IReadOnlyList<ActiveItemSlotState>>(
                Array.Empty<ActiveItemSlotState>());

        public IReadOnlyBindableProperty<IReadOnlyList<ActiveItemSlotState>> Slots =>
            _slots;

        public event Action<int> CooldownUseFailed;

        public void Dispose() => _bus.UnregisterHandler<ActiveItemUseFailed>(this);

        public void Handle(ActiveItemUseFailed message, IMessageSender sender)
        {
            IActiveItemOwnerBehaviour owner = GetPossessedOwner();

            if (owner is null || owner != message.Owner) return;

            ActiveItemEntry[] entries = owner.ActiveItems?.Value;
            int index = message.SlotIndex;

            if (entries is null || index < 0 || index >= entries.Length) return;
            float now = Time.time;

            if (entries[index].IsUsable() == false) return;
            if (entries[index].GetRemainingTimeSeconds(now) <= 0) return;

            UpdateSlots(owner, now);
            CooldownUseFailed?.Invoke(index);
        }

        public void Tick(float now) => UpdateSlots(GetPossessedOwner(), now);

        private void UpdateSlots(IActiveItemOwnerBehaviour owner, float now)
        {
            ActiveItemEntry[] entries = owner?.ActiveItems?.Value;
            IReadOnlyList<ActiveItemSlotState> previous = _slots.Value;
            int count = entries?.Length ?? 0;
            bool changed = count != previous.Count;

            _current.Clear();

            for (int i = 0; i < count; i++)
            {
                ActiveItemEntry entry = entries[i];

                Sprite icon = entry.Config is null
                    ? null
                    : _items.Get(entry.Config.Identifier).Icon;

                int seconds = Mathf.CeilToInt(entry.GetRemainingTimeSeconds(now));
                bool selected = owner.SelectedItemIndex == i;
                ActiveItemSlotState slot = new ActiveItemSlotState(
                    icon, seconds, selected);

                _current.Add(slot);
                changed = changed || slot.Matches(previous[i]) == false;
            }

            if (changed) _slots.Value = _current.ToArray();
        }

        private IActiveItemOwnerBehaviour GetPossessedOwner()
        {
            IEntityBehaviour entity = _entities.GetPossessedEntity();

            return entity is { IsValid: true }
                ? entity.GetBehaviour<IActiveItemOwnerBehaviour>()
                : null;
        }
    }
}
