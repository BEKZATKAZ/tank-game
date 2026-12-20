using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Client.Items.Pickups;
using Tanks.Localization;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using Tanks.UI.Gameplay.ItemDescription;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class ItemDescriptionTests : ViewModelTestBase<ItemDescriptionViewModel>
    {
        private ILocalizationDatabase _localization;
        private IClientItemDatabase _clientDatabase;
        private IItemDatabase _sharedDatabase;
        private IMessageBus _bus;
        private ITransform _playerTransform;

        protected override ItemDescriptionViewModel CreateViewModel()
        {
            _localization = Substitute.For<ILocalizationDatabase>();
            _clientDatabase = Substitute.For<IClientItemDatabase>();
            _sharedDatabase = Substitute.For<IItemDatabase>();
            _bus = Substitute.For<IMessageBus>();

            IClientEntityService entities = Substitute.For<IClientEntityService>();
            IEntityBehaviour player = Substitute.For<IEntityBehaviour>();
            _playerTransform = Substitute.For<ITransform>();

            player.IsValid.Returns(true);
            player.Transform.Returns(_playerTransform);
            entities.GetPossessedEntity().Returns(player);

            return new ItemDescriptionViewModel(
                _localization, _clientDatabase, _sharedDatabase, _bus, entities);
        }

        private void EnterPickup(ItemIdentifier id)
        {
            ViewModel.Handle(new PickupAreaEntered
            {
                ItemId = id,
                PickupId = new PickupId(1),
                PickupTransform = Substitute.For<ITransform>()
            }, null);
        }

        private void InitializeTryGet(string entryName, string value)
        {
            _localization
                .TryGet("Items", entryName, out Arg.Any<ILocalizedString>())
                .Returns(x =>
                {
                    if (string.IsNullOrEmpty(value)) return false;

                    ILocalizedString localized = Substitute.For<ILocalizedString>();
                    localized.Get().Returns(value);

                    // Set out parameter
                    x[2] = localized;
                    return true;
                });
        }

        private void RegisterMockItem(
            ItemIdentifier id, string name, string description, ItemTier tier, Color accentColor)
        {
            IItemConfig config = Substitute.For<IItemConfig>();
            IClientItemConfig clientConfig = Substitute.For<IClientItemConfig>();

            InitializeTryGet($"item.{id}.name", name);
            InitializeTryGet($"item.{id}.description", description);
            InitializeTryGet($"item.tier.{tier.ToString().ToLower()}", tier.ToString());

            config.Identifier.Returns(id);
            config.Tier.Returns(tier);

            clientConfig.Identifier.Returns(id);
            clientConfig.AccentColor.Returns(accentColor);

            _sharedDatabase.Get(id).Returns(config);
            _clientDatabase.Get(id).Returns(clientConfig);
        }

        [TestCase(ItemCategory.Passive)]
        [TestCase(ItemCategory.Active)]
        [TestCase(ItemCategory.Weapon)]
        public void Enter_ValidItem_ShowsLocalizedCategory(ItemCategory category)
        {
            ItemIdentifier id = new ItemIdentifier("test-id");
            string key = $"item.category.{category.ToString().ToLowerInvariant()}";
            string localizedName = $"Localized {category}";

            RegisterMockItem(id, "", "", ItemTier.Rare, Color.red);
            _sharedDatabase.Get(id).Category.Returns(category);
            InitializeTryGet(key, localizedName);

            EnterPickup(id);

            Assert.AreEqual(localizedName, ViewModel.CategoryName.Value);

            string updatedName = $"Updated {category}";

            InitializeTryGet(key, updatedName);
            _localization.LocaleChanged += Raise.Event<LocaleChangedEventHandler>("ru");

            Assert.AreEqual(updatedName, ViewModel.CategoryName.Value);
        }

        [TestCase("Test Name", null)]
        [TestCase(null, "Test Description")]
        [TestCase(null, null)]
        [TestCase("Test Name", "Test Description")]
        public void Enter_ValidItem_ShowsCorrect(string name, string description)
        {
            ItemIdentifier id = new ItemIdentifier("test-id");
            ItemTier tier = ItemTier.Rare;
            Color accentColor = Color.red;

            RegisterMockItem(id, name, description, tier, accentColor);
            EnterPickup(id);

            Assert.AreEqual(name ?? "", ViewModel.Name.Value);
            Assert.AreEqual(description ?? "", ViewModel.Description.Value);
            Assert.AreEqual(tier.ToString(), ViewModel.TierName.Value);
            Assert.AreEqual(accentColor, ViewModel.AccentColor.Value);

            _clientDatabase.Received(1).Get(Arg.Any<ItemIdentifier>());
            _sharedDatabase.Received(1).Get(Arg.Any<ItemIdentifier>());

            _localization.LocaleChanged += Raise.Event<LocaleChangedEventHandler>("ru");

            // After changing locale, UI should refresh
            _clientDatabase.Received(2).Get(id);
            _sharedDatabase.Received(2).Get(id);
        }

        [Test]
        public void OverlappingPickups_ShowClosestAsPlayerMoves()
        {
            ItemIdentifier id1 = new ItemIdentifier("id1");
            ItemIdentifier id2 = new ItemIdentifier("id2");
            PickupId pickup1 = new PickupId(1);
            PickupId pickup2 = new PickupId(2);
            ITransform firstPickup = Substitute.For<ITransform>();
            ITransform secondPickup = Substitute.For<ITransform>();

            firstPickup.WorldPosition.Returns(new float2(1, 0));
            secondPickup.WorldPosition.Returns(new float2(4, 0));

            RegisterMockItem(id1, "item-1", "", ItemTier.Epic, Color.red);
            RegisterMockItem(id2, "item-2", "", ItemTier.Legendary, Color.yellow);

            ViewModel.Handle(new PickupAreaEntered
            {
                ItemId = id1,
                PickupId = pickup1,
                PickupTransform = firstPickup
            }, null);

            ViewModel.Handle(new PickupAreaEntered
            {
                ItemId = id2,
                PickupId = pickup2,
                PickupTransform = secondPickup
            }, null);

            Assert.AreEqual("item-1", ViewModel.Name.Value);
            _playerTransform.WorldPosition.Returns(new float2(4, 0));

            ViewModel.RefreshClosestPickup();
            Assert.AreEqual("item-2", ViewModel.Name.Value);

            ViewModel.Handle(new PickupAreaLeft { PickupId = pickup2 }, null);

            Assert.AreEqual(1, ViewModel.Opacity.Value);
            Assert.AreEqual("item-1", ViewModel.Name.Value);

            ViewModel.Handle(new PickupAreaLeft { PickupId = pickup1 }, null);

            Assert.AreEqual(0, ViewModel.Opacity.Value);
        }

        [Test]
        public void Exit_NoHistory_HidesView()
        {
            ViewModel.Handle(new PickupAreaLeft { PickupId = new PickupId(1) }, null);

            Assert.AreEqual(0, ViewModel.Opacity.Value,
                "No pick-ups were registered before, the view should be hidden");
        }

        [Test]
        public void Dispose_UnregistersAllMessageHandlers()
        {
            ViewModel.Dispose();

            _bus.Received().UnregisterHandler<TilemapGenerated>(ViewModel);
            _bus.Received().UnregisterHandler<PickupAreaEntered>(ViewModel);
            _bus.Received().UnregisterHandler<PickupAreaLeft>(ViewModel);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Hidden_LocaleChange_DoesNotShowPreviousItem(bool resetRound)
        {
            ItemIdentifier id = new ItemIdentifier("test-id");
            RegisterMockItem(id, "Test", "Description", ItemTier.Rare, Color.red);
            EnterPickup(id);

            if (resetRound) ViewModel.Handle(new TilemapGenerated(), null);
            else ViewModel.Handle(new PickupAreaLeft { PickupId = new(1) }, null);

            _localization.LocaleChanged += Raise.Event<LocaleChangedEventHandler>("fr");

            Assert.AreEqual(0, ViewModel.Opacity.Value);
        }

        [Test]
        public void ResetRound_HidesImmediately()
        {
            ItemIdentifier id = new ItemIdentifier("id1");

            RegisterMockItem(id, "Test", "", ItemTier.Rare, Color.red);
            EnterPickup(id);
            Assert.AreEqual(ViewModel.Opacity.Value, 1);

            ViewModel.Handle(new TilemapGenerated(), null);
            Assert.AreEqual(ViewModel.Opacity.Value, 0);
        }
    }
}
