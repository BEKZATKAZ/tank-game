using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Items.Behaviours.OnPickup;
using Tanks.Core.Settings;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Tests.Items;

namespace Tanks.Client.Tests.Items
{
    public sealed class RetrofierTests : ItemBehaviourTestBase<RetrofierBehaviour>
    {
        private IFrameRateLimitService _frameRate;

        protected override RetrofierBehaviour CreateBehaviour() =>
            new RetrofierBehaviour(_frameRate);

        public override void Setup()
        {
            _frameRate = Substitute.For<IFrameRateLimitService>();
            base.Setup();
        }

        [Test]
        public void RemotePickup_DoesNotCapThisClient()
        {
            ItemIdentifier id = Config.Identifier;
            MockOwner.GetInstanceCountOf(id).Returns(1);
            Behaviour.OnPickup();

            _frameRate.DidNotReceiveWithAnyArgs().SetLimit(default, default);
        }

        [Test]
        public void LocalPickups_CapThenRestoreOnDeathAndCleanup()
        {
            MockOwner.IsLocalPlayer.Returns(true);
            ItemIdentifier id = Config.Identifier;

            MockOwner.GetInstanceCountOf(id).Returns(1);
            Behaviour.OnPickup();
            _frameRate.Received(1).SetLimit(MockOwner, 20);

            MockOwner.GetInstanceCountOf(id).Returns(2);
            PickUpCopy();
            _frameRate.Received(1).SetLimit(MockOwner, 15);

            MockOwner.GetInstanceCountOf(id).Returns(3);
            PickUpCopy();
            _frameRate.Received(1).RemoveLimit(MockOwner);

            Behaviour.OnHealthChanged(
                null, new HealthState(10, 100), new HealthState(0, 100));

            Behaviour.OnDestroy();

            _frameRate.Received(3).RemoveLimit(MockOwner);
        }
    }
}
