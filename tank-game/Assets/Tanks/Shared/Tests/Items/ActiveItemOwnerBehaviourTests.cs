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
using InventoryItemRemoved = Tanks.Shared.Items.ItemRemoved;
using Object = UnityEngine.Object;

namespace Tanks.Shared.Tests.Items
{
    public sealed class ActiveItemOwnerBehaviourTests
    {
        private const BindingFlags PRIVATE_INSTANCE =
            BindingFlags.Instance | BindingFlags.NonPublic;

        private ActiveItemOwnerBehaviour _owner;
        private ItemOwnerBehaviour _items;
        private IMessageBus _bus;

        [SetUp]
        public void SetUp()
        {
            _owner = new GameObject().AddComponent<ActiveItemOwnerBehaviour>();
            _items = _owner.GetComponent<ItemOwnerBehaviour>();
            IItemDatabase database = Substitute.For<IItemDatabase>();
            _bus = Substitute.For<IMessageBus>();

            database.GetBehaviourTypes(Arg.Any<ItemIdentifier>())
                .Returns(Array.Empty<Type>());

            typeof(ItemOwnerBehaviour).GetField("_bus", PRIVATE_INSTANCE)
                .SetValue(_items, _bus);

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
            _items.PickupItem(replacement, default);

            Assert.That(_owner.SelectedItemIndex, Is.EqualTo(last));
            Assert.That(selected.Config, Is.SameAs(replacement));
            Assert.That(selected.GetRemainingTimeSeconds(10), Is.Zero);
        }

        [Test]
        public void Drop_RemovesOneInstanceAndDestroysAllOfItsBehaviours()
        {
            IItemConfig item = MakeActiveItem("duplicate");
            ActiveItemBehaviourBase retained = Substitute.For<ActiveItemBehaviourBase>();
            ItemBehaviourBase retainedExtra = Substitute.For<ItemBehaviourBase>();
            ActiveItemBehaviourBase dropped = Substitute.For<ActiveItemBehaviourBase>();
            ItemBehaviourBase droppedExtra = Substitute.For<ItemBehaviourBase>();

            Dictionary<ItemIdentifier, PickedUpItemEntry> entries =
                (Dictionary<ItemIdentifier, PickedUpItemEntry>)typeof(ItemOwnerBehaviour)
                    .GetField("_items", PRIVATE_INSTANCE).GetValue(_items);

            entries.Add(item.Identifier, new PickedUpItemEntry
            {
                InstanceCount = 2,
                BehaviourCountPerInstance = 2,
                Behaviours = new List<ItemBehaviourBase>
                {
                    retained, retainedExtra, dropped, droppedExtra
                }
            });

            InvokeOwner("OnItemPickedUp", new ItemPickedUp
            {
                ActiveSlot = 0,
                ItemConfig = item
            });

            InvokeOwner("OnItemPickedUp", new ItemPickedUp
            {
                ActiveSlot = 1,
                ItemConfig = item
            });

            _owner.DropSelectedItem();
            InvokeOwner("ApplyConfirmedUse", 0, false, 0f);

            Assert.That(_owner.ActiveItems.Value[1].Config, Is.Null);
            Assert.That(_owner.ActiveItems.Value[0].Config, Is.SameAs(item));
            Assert.That(_items.GetInstanceCountOf(item.Identifier), Is.EqualTo(1));
            Assert.That(_items.GetAllBehaviours(),
                Is.EqualTo(new ItemBehaviourBase[] { retained, retainedExtra }));

            retained.DidNotReceive().OnDestroy();
            retainedExtra.DidNotReceive().OnDestroy();
            retained.Received(1).OnActiveUse();

            dropped.Received(1).OnDestroy();
            droppedExtra.Received(1).OnDestroy();
            dropped.DidNotReceive().OnActiveUse();
        }

        [Test]
        public void Drop_LastInstanceClearsCooldownAndNotifiesOnlyOnce()
        {
            IItemConfig item = MakeActiveItem("drop");
            InventoryItemRemoved removed = default;
            int removalCount = 0;

            _items.ItemRemoved += message =>
            {
                removed = message;
                removalCount++;
            };

            _items.PickupItem(item, default);
            int index = _owner.SelectedItemIndex;
            ActiveItemEntry slot = _owner.ActiveItems.Value[index];

            Assert.That(slot.TryUse(0), Is.True);
            _owner.DropSelectedItem();
            _owner.DropSelectedItem();

            Assert.That(slot.Config, Is.Null);
            Assert.That(slot.GetRemainingTimeSeconds(0), Is.Zero);
            Assert.That(_owner.GetPickupSlot(), Is.EqualTo(index));
            Assert.That(_items.Items, Is.Empty);
            Assert.That(_items.GetInstanceCountOf(item.Identifier), Is.Zero);
            Assert.That(removalCount, Is.EqualTo(1));
            Assert.That(removed.Owner, Is.SameAs(_items));
            Assert.That(removed.ItemConfig, Is.SameAs(item));
            Assert.That(removed.ItemId, Is.EqualTo(item.Identifier));

            _bus.Received(1).Publish(Arg.Any<InventoryItemRemoved>(), _items);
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
            typeof(ActiveItemOwnerBehaviour)
                .GetMethod(method, PRIVATE_INSTANCE)
                .Invoke(_owner, args);
        }
    }
}
