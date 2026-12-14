using NSubstitute;
using NUnit.Framework;
using System.Collections.Generic;
using Tanks.Server.Items.Pickups;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Stats;
using Tanks.Utils;

namespace Tanks.Server.Tests.Items
{
    public class PickupAreaTests
    {
        private IItemDatabase _database;
        private IItemOwnerBehaviour _owner;
        private IStatOwnerBehaviour _statOwner;
        private PickupArea _component;

        [SetUp]
        public void SetUp()
        {
            _database = Substitute.For<IItemDatabase>();
            _owner = Substitute.For<IItemOwnerBehaviour>();
            _statOwner = Substitute.For<IStatOwnerBehaviour>();

            _owner.GetBehaviour<IStatOwnerBehaviour>().Returns(_statOwner);
            _component = new PickupArea(_database);
            _component.Initialize(Substitute.For<IPickupBehaviour>());
        }

        [TestCase(ItemCategory.Passive)]
        [TestCase(ItemCategory.Weapon)]
        public void PickUp_NonActiveItemsIgnoreActiveSlots(ItemCategory category)
        {
            ItemIdentifier itemId = new ItemIdentifier("test-id");
            PickupId pickupId = new PickupId(2);

            IItemConfig config = Substitute.For<IItemConfig>();
            config.Category.Returns(category);
            config.PlayerStats.Returns(new Dictionary<StatType, PlayerStat>());
            config.ItemStats.Returns(new Dictionary<string, ItemStat>());

            _database.Get(itemId).Returns(config);
            bool pickedUp = _component.PickUp(_owner, itemId, pickupId);

            Assert.That(pickedUp, Is.True);
            _owner.Received(1).PickupItem(config, pickupId);
        }

        [TestCase(true, true, false)]
        [TestCase(false, false, false)]
        [TestCase(false, true, true)]
        public void PickUp_ActiveItemRequiresFreeSlotAndNoDuplicate(
            bool duplicate, bool hasFreeSlot, bool expected)
        {
            ItemIdentifier id = new ItemIdentifier("incoming");
            PickupId pickupId = new PickupId(2);

            IItemConfig incoming = Substitute.For<IItemConfig>();
            IItemConfig held = Substitute.For<IItemConfig>();

            IActiveItemOwnerBehaviour active =
                Substitute.For<IActiveItemOwnerBehaviour>();

            ActiveItemEntry occupied = new ActiveItemEntry();
            ActiveItemEntry otherSlot = new ActiveItemEntry();
            PlayerStat stat = new PlayerStat { Value = 5 };

            incoming.Category.Returns(ItemCategory.Active);
            incoming.Identifier.Returns(id);

            incoming.PlayerStats.Returns(new Dictionary<StatType, PlayerStat>
            {
                [StatType.Speed] = stat
            });

            held.Identifier.Returns(duplicate ? id : new ItemIdentifier("held"));
            occupied.Initialize(held);
            otherSlot.Initialize(hasFreeSlot ? null : held);

            // Put the empty slot first to ensure the duplicate scan still runs.
            active.ActiveItems.Returns(new BindableProperty<ActiveItemEntry[]>(
                new[] { otherSlot, occupied }));

            _owner.GetBehaviour<IActiveItemOwnerBehaviour>().Returns(active);
            _database.Get(id).Returns(incoming);

            bool pickedUp = _component.PickUp(_owner, id, pickupId);

            Assert.That(pickedUp, Is.EqualTo(expected));
            int expectedCalls = expected ? 1 : 0;
            _owner.Received(expectedCalls).PickupItem(incoming, pickupId);

            _statOwner.Received(expectedCalls)
                .AddStat(StatType.Speed, stat.ValueType, stat.Value, stat.Duration);
        }

        [Test]
        public void PickUp_WithPlayerStats_AddsStats()
        {
            ItemIdentifier itemId = new ItemIdentifier("test-id");

            PlayerStat stat = new PlayerStat
            {
                ValueType = StatValueType.Flat,
                Value = 5,
                Duration = 10
            };

            IItemConfig config = Substitute.For<IItemConfig>();
            config.PlayerStats.Returns(new Dictionary<StatType, PlayerStat>
            {
                [StatType.Speed] = stat
            });

            _database.Get(itemId).Returns(config);
            _component.PickUp(_owner, itemId, default);
            _statOwner.Received(1).AddStat(StatType.Speed, stat.ValueType, stat.Value, stat.Duration);
        }

        [Test]
        public void PickUp_NoPlayerStats_DoesNothing()
        {
            ItemIdentifier itemId = new ItemIdentifier("test-id");

            IItemConfig config = Substitute.For<IItemConfig>();
            config.PlayerStats.Returns(new Dictionary<StatType, PlayerStat>());

            _database.Get(itemId).Returns(config);
            _component.PickUp(_owner, itemId, default);

            _statOwner.DidNotReceiveWithAnyArgs()
                .AddStat(default, default, default, default);
        }
    }
}
