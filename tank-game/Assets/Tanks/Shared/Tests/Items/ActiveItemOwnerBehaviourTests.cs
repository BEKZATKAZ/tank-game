using System;
using System.Collections.Generic;
using System.Reflection;
using NSubstitute;
using NUnit.Framework;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tanks.Shared.Tests.Items
{
    public sealed class ActiveItemOwnerBehaviourTests
    {
        private const BindingFlags PRIVATE_INSTANCE =
            BindingFlags.Instance | BindingFlags.NonPublic;

        private ActiveItemOwnerBehaviour _owner;
        private ItemOwnerBehaviour _items;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject().AddComponent<ActiveItemOwnerBehaviour>();
            _items = _owner.GetComponent<ItemOwnerBehaviour>();
            IItemDatabase database = Substitute.For<IItemDatabase>();

            database.GetBehaviourTypes(Arg.Any<ItemIdentifier>())
                .Returns(Array.Empty<Type>());

            typeof(ItemOwnerBehaviour).GetField("_bus", PRIVATE_INSTANCE)
                .SetValue(_items, Substitute.For<IMessageBus>());

            typeof(ItemOwnerBehaviour).GetField("_database", PRIVATE_INSTANCE)
                .SetValue(_items, database);

            typeof(ActiveItemOwnerBehaviour).GetField("_slotCount", PRIVATE_INSTANCE)
                .SetValue(_owner, 2);

            InvokeOwner("OnInitialize");
        }

        [TearDown]
        public void TearDown()
        {
            if (_owner) Object.DestroyImmediate(_owner.gameObject);
        }

        [Test]
        public void EmptySlot_CannotStartCooldown()
        {
            ActiveItemEntry item = _owner.ActiveItems.Value[_owner.SelectedItemIndex];

            Assert.That(item.TryUse(10), Is.False);
            Assert.That(item.GetRemainingTimeSeconds(10), Is.Zero);
        }

        [Test]
        public void Pickup_FillsEmptySlotsThenReplacesSelection()
        {
            IItemConfig item = MakeActiveItem("first");
            IItemConfig replacement = MakeActiveItem("replacement");
            int last = _owner.SlotCount - 1;

            _owner.SelectItem(last);
            _owner.SelectItem(_owner.SlotCount);

            for (int i = 0; i < _owner.SlotCount; i++)
            {
                _items.PickupItem(item, default(PickupId));

                Assert.That(_owner.ActiveItems.Value[i].Config, Is.SameAs(item));
            }

            ActiveItemEntry selected = _owner.ActiveItems.Value[last];

            Assert.That(selected.TryUse(10), Is.True);
            _items.PickupItem(replacement, default(PickupId));

            Assert.That(_owner.SelectedItemIndex, Is.EqualTo(last));
            Assert.That(selected.Config, Is.SameAs(replacement));
            Assert.That(selected.GetRemainingTimeSeconds(10), Is.Zero);
        }

        [Test]
        public void Pickup_UsesAuthoritativeSlotAndStopsOnlyReplacedCopy()
        {
            IItemConfig item = MakeActiveItem("duplicate");
            IItemConfig replacement = MakeActiveItem("replacement");
            ActiveItemBehaviourBase first = Substitute.For<ActiveItemBehaviourBase>();
            ActiveItemBehaviourBase second = Substitute.For<ActiveItemBehaviourBase>();

            Dictionary<ItemIdentifier, PickedUpItemEntry> entries =
                (Dictionary<ItemIdentifier, PickedUpItemEntry>)typeof(ItemOwnerBehaviour)
                    .GetField("_items", PRIVATE_INSTANCE).GetValue(_items);

            entries.Add(item.Identifier, new PickedUpItemEntry
            {
                InstanceCount = 2,
                Behaviours = new List<ItemBehaviourBase> { first, second }
            });

            InvokeOwner("OnItemPickedUp", new ItemPickedUp
            {
                ActiveSlot = 0,
                ItemConfig = item,
                NewBehaviours = new[] { first }
            });

            InvokeOwner("OnItemPickedUp", new ItemPickedUp
            {
                ActiveSlot = 1,
                ItemConfig = item,
                NewBehaviours = new[] { second }
            });

            _owner.SelectItem(0);

            InvokeOwner("OnItemPickedUp", new ItemPickedUp
            {
                ActiveSlot = 1,
                ItemConfig = replacement
            });

            InvokeOwner("ApplyConfirmedUse", 0, false, 0f);

            Assert.That(_owner.ActiveItems.Value[1].Config, Is.SameAs(replacement));
            Assert.That(_items.GetInstanceCountOf(item.Identifier), Is.EqualTo(1));
            Assert.That(_items.GetAllBehaviours(), Is.EqualTo(new[] { first }));
            first.DidNotReceive().OnRemoved();
            first.DidNotReceive().OnDestroy();
            first.Received(1).OnActiveUse();
            second.Received(1).OnRemoved();
            second.Received(1).OnDestroy();
            second.DidNotReceive().OnActiveUse();
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Confirmation_UsesConfirmedSlotAndPreservesPrediction(bool predicted)
        {
            const float requestedAt = 10;
            const float confirmedAt = 11;
            IItemConfig used = MakeActiveItem("used");
            IItemConfig other = MakeActiveItem("other");
            IItemOwnerBehaviour items = Substitute.For<IItemOwnerBehaviour>();
            ActiveItemBehaviourBase behaviour = Substitute.For<ActiveItemBehaviourBase>();
            int usedIndex = _owner.SlotCount - 1;

            items.GetBehavioursOf(used.Identifier)
                .Returns(new ItemBehaviourBase[] { behaviour });

            typeof(ActiveItemOwnerBehaviour).GetField("_owner", PRIVATE_INSTANCE)
                .SetValue(_owner, items);

            _owner.OverrideItem(0, other);
            _owner.OverrideItem(usedIndex, used);
            ActiveItemEntry entry = _owner.ActiveItems.Value[usedIndex];

            if (predicted) Assert.That(entry.TryUse(requestedAt), Is.True);

            _owner.SelectItem(0);
            InvokeOwner("ApplyConfirmedUse", usedIndex, predicted, confirmedAt);

            behaviour.Received(1).OnActiveUse();
            Assert.That(_owner.SelectedItemIndex, Is.Zero);
            Assert.That(_owner.ActiveItems.Value[0].GetRemainingTimeSeconds(confirmedAt),
                Is.Zero);
            Assert.That(entry.LastUsedTime, Is.EqualTo(predicted ? requestedAt : confirmedAt));
            Assert.That(entry.TryUse(confirmedAt), Is.False);
            Assert.That(entry.TryUse(entry.LastUsedTime + used.ActiveConfig.CooldownSeconds),
                Is.True);
        }

        private static IItemConfig MakeActiveItem(string id)
        {
            IItemConfig item = Substitute.For<IItemConfig>();

            item.Identifier.Returns(new ItemIdentifier(id));
            item.Category.Returns(ItemCategory.Active);
            item.ActiveConfig.Returns(new ActiveItemConfig(cooldown: 4));

            return item;
        }

        private void InvokeOwner(string method, params object[] args)
        {
            typeof(ActiveItemOwnerBehaviour).GetMethod(method, PRIVATE_INSTANCE)
                .Invoke(_owner, args);
        }
    }
}
