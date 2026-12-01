using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Items.Behaviours.OnPickup;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Messaging;
using Unity.Mathematics;

namespace Tanks.Client.Tests.Items.Behaviours
{
    public sealed class RandomTeleportTests
    {
        [Test]
        public void Pickup_ReadsMapGeneratedBeforeBehaviourCreation()
        {
            const int WALL_WIDTH = 4;
            MessageBus bus = new MessageBus();
            using CurrentTilemapService tilemap = new CurrentTilemapService(bus);
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            IItemConfig config = Substitute.For<IItemConfig>();

            owner.Transform.WorldPosition.Returns(new float2(1000));
            tilemap.Subscribe();
            bus.Publish(new TilemapGenerated
            {
                Settings = new TilemapGenerationSettings { WallWidth = WALL_WIDTH },
                Resolution = new int2(1)
            }, null);

            RandomTeleportBehaviour behaviour = new RandomTeleportBehaviour(tilemap);
            behaviour.Initialize(owner, config);

            behaviour.OnPickup();

            owner.Transform.Received(1).WorldPosition = new float2(WALL_WIDTH * 1.5f);
        }
    }
}
