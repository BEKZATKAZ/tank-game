using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Items.Data;
using Tanks.UI.Gameplay.ActiveItems;
using Tanks.Utils;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class ActiveItemsViewModelTests
    {
        private IClientEntityService _entities;
        private IClientItemDatabase _items;
        private ActiveItemsViewModel _model;

        [SetUp]
        public void SetUp()
        {
            _entities = Substitute.For<IClientEntityService>();
            _items = Substitute.For<IClientItemDatabase>();
            _model = new ActiveItemsViewModel(_entities, _items);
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
                config.ActiveConfig.Returns(new ActiveItemConfig { CooldownSeconds = 2.5f });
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
