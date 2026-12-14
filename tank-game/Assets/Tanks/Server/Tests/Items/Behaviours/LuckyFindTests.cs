using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Adapters;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Tests.Items;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class LuckyFindTests : ItemBehaviourTestBase<LuckyFindBehaviour>
    {
        private IItemDatabase _items;
        private IPickupSpawnBehaviour _spawner;

        public override void Setup()
        {
            _items = Substitute.For<IItemDatabase>();
            _spawner = Substitute.For<IPickupSpawnBehaviour>();

            base.Setup();
        }

        protected override LuckyFindBehaviour CreateBehaviour() =>
            new LuckyFindBehaviour(_items, _spawner);

        protected override void InitializeConfig()
        {
            AddItemStat("radius",
                new ItemStat { Value = 3, Type = ItemStatType.Flat });
        }

        [Test]
        public void Use_WithNoItems_DoesNotSpawnPickup()
        {
            ITransform transform = Substitute.For<ITransform>();

            _items.Items.Returns(System.Array.Empty<IItemConfig>());
            MockOwner.Transform.Returns(transform);

            Behaviour.OnActiveUse();

            _spawner.DidNotReceive().SpawnEveryoneRpc(Arg.Any<PickupSpawned>());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Use_SpawnsAvailableItemAtExpectedPosition(bool hitWall)
        {
            IItemConfig available = Substitute.For<IItemConfig>();
            ITransform transform = Substitute.For<ITransform>();
            ItemIdentifier id = new ItemIdentifier("available-item");
            float2 position = new float2(1000, 1000);
            float2 right = new float2(1, 0);
            float2 offset = right * Config.GetStat("radius").Value;
            float2 expected = hitWall ? position + offset : position;

            available.Identifier.Returns(id);
            _items.Items.Returns(new[] { available });
            MockOwner.Transform.Returns(transform);
            transform.WorldPosition.Returns(position);
            transform.Right.Returns(right);

            GameObject wall = null;

            try
            {
                if (hitWall)
                {
                    wall = new GameObject("Lucky Find wall");
                    wall.transform.position = (Vector2)(position + offset * 0.5f);
                    wall.AddComponent<BoxCollider2D>().size = Vector2.one * 0.25f;
                    Physics2D.SyncTransforms();
                }

                Behaviour.OnActiveUse();

                _spawner.Received(1).SpawnEveryoneRpc(Arg.Is<PickupSpawned>(
                    pickup => pickup.ItemId.Equals(id) &&
                        pickup.WorldPosition.Equals(expected)));
            }
            finally
            {
                if (wall) Object.DestroyImmediate(wall);
            }
        }
    }
}
