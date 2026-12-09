using System.Collections.Generic;
using Tanks.Client.Items;
using Tanks.Shared.Adapters;
using Tanks.Shared.Items.Pickups;
using UnityEngine;

namespace Tanks.UI.Gameplay.Minimap
{
    public sealed partial class MinimapViewModel
    {
        public IReadOnlyList<(Vector2 Position, Color AccentColor)> Pickups => _pickups;

        private readonly IPickupSpawnBehaviour _pickupSpawner;
        private readonly IClientItemDatabase _itemDatabase;
        private readonly List<(Vector2, Color)> _pickups = new List<(Vector2, Color)>();

        private void UpdatePickups()
        {
            if (_pickupSpawner == null) return;

            foreach (IPickupBehaviour pickup in _pickupSpawner.GetActivePickups())
            {
                ITransform transform = pickup.Transform;

                if (transform is not { IsValid: true } ||
                    Map.TryProject((Vector2)transform.WorldPosition,
                        out Vector2 position) == false)
                {
                    continue;
                }

                Color color = _itemDatabase.Get(pickup.ItemId).AccentColor;
                color.a = 1;
                _pickups.Add((position, color));
            }
        }
    }
}
