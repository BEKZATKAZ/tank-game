using System;
using System.Collections.Generic;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Shared.Entities;
using Tanks.Shared.Items.Active;
using Tanks.Utils;
using UnityEngine;

namespace Tanks.UI.Gameplay.ActiveItems
{
    public sealed class ActiveItemsViewModel : IViewModel
    {
        public ActiveItemsViewModel(
            IClientEntityService entities, IClientItemDatabase items)
        {
            _entities = entities;
            _items = items;
        }

        private readonly IClientEntityService _entities;
        private readonly IClientItemDatabase _items;
        private readonly List<ActiveItemSlotState> _current =
            new List<ActiveItemSlotState>();

        private readonly BindableProperty<IReadOnlyList<ActiveItemSlotState>> _slots =
            new BindableProperty<IReadOnlyList<ActiveItemSlotState>>(
                Array.Empty<ActiveItemSlotState>());

        public IReadOnlyBindableProperty<IReadOnlyList<ActiveItemSlotState>> Slots =>
            _slots;

        public void Tick(float now)
        {
            IEntityBehaviour entity = _entities.GetPossessedEntity();

            IActiveItemOwnerBehaviour owner = entity is { IsValid: true }
                ? entity.GetBehaviour<IActiveItemOwnerBehaviour>()
                : null;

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
                ActiveItemSlotState slot = new ActiveItemSlotState(icon, seconds, selected);

                _current.Add(slot);
                changed = changed || slot.Matches(previous[i]) == false;
            }

            if (changed) _slots.Value = _current.ToArray();
        }
    }
}
