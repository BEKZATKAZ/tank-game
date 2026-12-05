using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Messaging;
using Tanks.UI.Gameplay.ActiveItems;
using Tanks.Utils;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class ActiveItemsViewModelTests
    {
        private IClientEntityService _entities;
        private IClientItemDatabase _items;
        private MessageBus _bus;
        private ActiveItemsViewModel _model;

        [SetUp]
        public void SetUp()
        {
            _entities = Substitute.For<IClientEntityService>();
            _items = Substitute.For<IClientItemDatabase>();
            _bus = new MessageBus();
            _model = new ActiveItemsViewModel(_entities, _items, _bus);
        }

        [TearDown]
        public void TearDown() => _model.Dispose();

        [Test]
        public void UseFailed_ReportsTheFailedSlotForEveryCoolingDownAttempt()
        {
            ActiveItemEntry used = CreateActiveItem();
            IActiveItemOwnerBehaviour owner = Possess(new ActiveItemEntry(), used);
            List<int> failures = new List<int>();

            _model.CooldownUseFailed += failures.Add;
            _model.Tick(Time.time);
            Assert.That(used.TryUse(Time.time), Is.True);

            PublishUseFailed(owner, 1);
            PublishUseFailed(owner, 1);

            Assert.That(failures, Is.EqualTo(new[] { 1, 1 }));
            Assert.That(_model.Slots.Value[1].Seconds, Is.Positive);
        }

        [Test]
        public void UseFailed_IgnoresOtherOwnersAndSlotsWithoutLiveCooldown()
        {
            ActiveItemEntry active = CreateActiveItem();
            ActiveItemEntry expired = CreateActiveItem();
            ActiveItemEntry ready = CreateActiveItem();
            IActiveItemOwnerBehaviour otherOwner = Possess(active);

            IActiveItemOwnerBehaviour owner = Possess(
                active, expired, ready, new ActiveItemEntry());

            List<int> failures = new List<int>();

            _model.CooldownUseFailed += failures.Add;
            Assert.That(active.TryUse(Time.time), Is.True);

            Assert.That(expired.TryUse(Time.time - expired.Config.ActiveConfig
                .CooldownSeconds - 1), Is.True);

            PublishUseFailed(otherOwner, 0);
            PublishUseFailed(owner, -1);
            PublishUseFailed(owner, owner.ActiveItems.Value.Length);
            PublishUseFailed(owner, 1);
            PublishUseFailed(owner, 2);
            PublishUseFailed(owner, 3);

            _entities.GetPossessedEntity().IsValid.Returns(false);
            PublishUseFailed(owner, 0);

            Assert.That(failures, Is.Empty);
        }

        [Test]
        public void Tick_ShowsIconAndSelectionAndCountsDownTheUsedSlot()
        {
            const float started = 12;
            Texture2D texture = new Texture2D(2, 2);
            Sprite icon = Sprite.Create(texture, new Rect(0, 0, 2, 2), Vector2.zero);

            try
            {
                IItemConfig config = Substitute.For<IItemConfig>();
                IClientItemConfig clientConfig = Substitute.For<IClientItemConfig>();
                ItemIdentifier id = new ItemIdentifier("active");

                config.Identifier.Returns(id);
                config.ActiveConfig.Returns(new ActiveItemConfig(cooldown: 2.5f));
                clientConfig.Icon.Returns(icon);
                _items.Get(id).Returns(clientConfig);

                ActiveItemEntry used = new ActiveItemEntry();

                used.Initialize(config);
                IActiveItemOwnerBehaviour owner = Possess(new ActiveItemEntry(), used);

                _model.Tick(started);

                Assert.That(_model.Slots.Value[0].Selected, Is.True);
                Assert.That(_model.Slots.Value[1].Icon, Is.SameAs(icon));
                Assert.That(_model.Slots.Value[1].Seconds, Is.Zero);

                owner.SelectedItemIndex.Returns(1);
                Assert.That(used.TryUse(started), Is.True);

                _model.Tick(started);

                Assert.That(_model.Slots.Value[0].Selected, Is.False);
                Assert.That(_model.Slots.Value[0].Seconds, Is.Zero);
                Assert.That(_model.Slots.Value[1].Selected, Is.True);
                Assert.That(_model.Slots.Value[1].Seconds, Is.EqualTo(3));

                _model.Tick(started + 1);

                Assert.That(_model.Slots.Value[1].Seconds, Is.EqualTo(2));

                _model.Tick(started + config.ActiveConfig.CooldownSeconds);

                Assert.That(_model.Slots.Value[1].Seconds, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(icon);
                Object.DestroyImmediate(texture);
            }
        }

        [Test]
        public void Tick_PossessionChangeReplacesSlotsAndClearsAnInvalidEntity()
        {
            IActiveItemOwnerBehaviour first = Possess(
                new ActiveItemEntry(), new ActiveItemEntry());

            first.SelectedItemIndex.Returns(1);
            _model.Tick(0);

            Possess(new ActiveItemEntry());
            _model.Tick(0);

            Assert.That(_model.Slots.Value.Count, Is.EqualTo(1));
            Assert.That(_model.Slots.Value[0].Selected, Is.True);

            _entities.GetPossessedEntity().IsValid.Returns(false);
            _model.Tick(0);

            Assert.That(_model.Slots.Value, Is.Empty);
        }

        private ActiveItemEntry CreateActiveItem()
        {
            IItemConfig config = Substitute.For<IItemConfig>();
            IClientItemConfig clientConfig = Substitute.For<IClientItemConfig>();
            ItemIdentifier id = new ItemIdentifier("active");

            config.Identifier.Returns(id);
            config.ActiveConfig.Returns(new ActiveItemConfig(cooldown: 2.5f));
            _items.Get(id).Returns(clientConfig);

            ActiveItemEntry entry = new ActiveItemEntry();

            entry.Initialize(config);
            return entry;
        }

        private void PublishUseFailed(IActiveItemOwnerBehaviour owner, int index)
        {
            _bus.Publish(new ActiveItemUseFailed { Owner = owner, SlotIndex = index },
                Substitute.For<IMessageSender>());
        }

        private IActiveItemOwnerBehaviour Possess(params ActiveItemEntry[] entries)
        {
            IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
            IActiveItemOwnerBehaviour owner = Substitute.For<IActiveItemOwnerBehaviour>();

            entity.IsValid.Returns(true);
            entity.GetBehaviour<IActiveItemOwnerBehaviour>().Returns(owner);
            owner.ActiveItems.Returns(new BindableProperty<ActiveItemEntry[]>(entries));
            _entities.GetPossessedEntity().Returns(entity);

            return owner;
        }
    }
}
