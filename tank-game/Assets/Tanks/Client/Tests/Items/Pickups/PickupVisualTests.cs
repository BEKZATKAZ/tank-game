using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Items;
using Tanks.Client.Items.Pickups;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using UnityEngine;

namespace Tanks.Client.Tests.Items.Pickups
{
    public class PickupVisualTests
    {
        private PickupView _component;
        private IItemDatabase _sharedDatabase;
        private IClientItemDatabase _clientDatabase;

        [SetUp]
        public void Setup()
        {
            _sharedDatabase = Substitute.For<IItemDatabase>();
            _clientDatabase = Substitute.For<IClientItemDatabase>();

            _component = new PickupView(_sharedDatabase, _clientDatabase);
            _component.Initialize(Substitute.For<IPickupBehaviour>());
        }

        [TearDown]
        public void TearDown()
        {
            _component.Destroy();
        }

        [Test]
        public void Spawn_AssignsVisuals()
        {
            ItemIdentifier id = new ItemIdentifier("test");
            IClientItemConfig config = Substitute.For<IClientItemConfig>();

            Sprite icon = Sprite.Create(null, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f));
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");

            Material iconMaterial = new Material(shader);
            config.IconMaterial.Returns(iconMaterial);

            config.Icon.Returns(icon);
            config.AccentColor.Returns(Color.red);

            _clientDatabase.Get(id).Returns(config);
            _component.Handle(new PickupSpawned { ItemId = id });

            Assert.AreEqual(
                icon, _component.IconRenderer.sprite,
                "Icon sprite dismatch");

            Assert.AreEqual(
                Color.red, _component.GlowRenderer.color,
                "Glow color dismatch");
        }
    }
}
