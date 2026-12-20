using System;
using System.Collections.Generic;
using Tanks.Client.Effects;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Client.Items.Pickups;
using Tanks.Localization;
using Tanks.Shared.Entities;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using Tanks.UI.Items;
using Tanks.Utils;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Gameplay.ItemDescription
{
    public sealed class ItemDescriptionViewModel :
        IViewModel,
        IMessageHandler<TilemapGenerated>,
        IMessageHandler<PickupAreaEntered>,
        IMessageHandler<PickupAreaLeft>,
        IDisposable
    {
        public ItemDescriptionViewModel(
            ILocalizationDatabase localization,
            IClientItemDatabase clientItemDatabase,
            IItemDatabase itemDatabase,
            IMessageBus bus,
            IClientEntityService entities)
        {
            _bus = bus;
            _entities = entities;
            _bus.RegisterHandler<TilemapGenerated>(this);
            _bus.RegisterHandler<PickupAreaEntered>(this);
            _bus.RegisterHandler<PickupAreaLeft>(this);

            _formatter = new ItemDescriptionFormatter(localization);
            _localization = localization;
            _localization.LocaleChanged += OnLocaleChanged;

            _clientDatabase = clientItemDatabase;
            _sharedDatabase = itemDatabase;
            _enteredPickups = new Dictionary<PickupId, PickupAreaEntered>();
        }

        public BindableProperty<string> Name { get; } = new();
        public BindableProperty<string> CategoryName { get; } = new();
        public BindableProperty<string> Description { get; } = new();
        public BindableProperty<string> TierName { get; } = new();
        public BindableProperty<Sprite> Icon { get; } = new();
        public BindableProperty<Color> AccentColor { get; } = new();
        public BindableProperty<float> Opacity { get; } = new();

        private readonly Dictionary<PickupId, PickupAreaEntered> _enteredPickups;
        private readonly ILocalizationDatabase _localization;
        private readonly IClientItemDatabase _clientDatabase;
        private readonly IItemDatabase _sharedDatabase;
        private readonly IMessageBus _bus;
        private readonly IClientEntityService _entities;
        private readonly ItemDescriptionFormatter _formatter;

        private ItemIdentifier _currentEnteredItemId;

        public void Dispose()
        {
            _localization.LocaleChanged -= OnLocaleChanged;
            _bus.UnregisterHandler<TilemapGenerated>(this);
            _bus.UnregisterHandler<PickupAreaEntered>(this);
            _bus.UnregisterHandler<PickupAreaLeft>(this);
        }

        public void SetConfig(IEffectListConfig config)
        {
            _formatter.SetConfig(config);
        }

        private void OnLocaleChanged(string locale)
        {
            if (_currentEnteredItemId == default) return;
            Reset(_currentEnteredItemId);
        }

        private void Reset(ItemIdentifier itemId)
        {
            IClientItemConfig clientConfig = _clientDatabase.Get(itemId);
            IItemConfig sharedConfig = _sharedDatabase.Get(itemId);

            ItemDescriptionData data = _formatter.Format(sharedConfig, clientConfig);
            Name.Value = data.Name;
            CategoryName.Value = data.CategoryName;
            Description.Value = data.Description;
            TierName.Value = data.TierName;
            Icon.Value = data.ClientConfig.Icon;
            AccentColor.Value = data.ClientConfig.AccentColor;
            Opacity.Value = 1;
        }

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            _enteredPickups.Clear();
            _currentEnteredItemId = default;
            Opacity.Value = 0;
        }

        public void Handle(PickupAreaLeft message, IMessageSender sender)
        {
            _enteredPickups.Remove(message.PickupId);
            RefreshClosestPickup();
        }

        public void Handle(PickupAreaEntered message, IMessageSender sender)
        {
            _enteredPickups[message.PickupId] = message;
            RefreshClosestPickup();
        }

        public void RefreshClosestPickup()
        {
            ItemIdentifier closestItemId = default;
            float closestDistance = float.PositiveInfinity;
            IEntityBehaviour player = _entities.GetPossessedEntity();

            if (player is not { IsValid: true })
            {
                _currentEnteredItemId = default;
                Opacity.Value = 0;
                return;
            }

            float2 playerPosition = player.Transform.WorldPosition;

            foreach (PickupAreaEntered pickup in _enteredPickups.Values)
            {
                float distance = math.distancesq(
                    playerPosition, pickup.PickupTransform.WorldPosition);

                if (distance >= closestDistance) continue;

                closestDistance = distance;
                closestItemId = pickup.ItemId;
            }

            if (closestItemId == _currentEnteredItemId) return;

            _currentEnteredItemId = closestItemId;

            if (closestItemId == default)
            {
                Opacity.Value = 0;
                return;
            }

            Reset(closestItemId);
        }
    }
}
