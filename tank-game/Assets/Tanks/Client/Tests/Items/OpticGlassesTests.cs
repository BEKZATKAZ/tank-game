using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Items;
using Tanks.Client.Rendering;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;

namespace Tanks.Client.Tests.Items
{
    public sealed class OpticGlassesTests
    {
        [Test]
        public void Copies_StackOnlyWhileTheirOwnerIsPossessed()
        {
            IClientEntityService entities = Substitute.For<IClientEntityService>();
            ICameraZoomService zoom = Substitute.For<ICameraZoomService>();
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            IEntityBehaviour tank = Substitute.For<IEntityBehaviour>();
            IEntityBehaviour other = Substitute.For<IEntityBehaviour>();

            tank.IsValid.Returns(true);
            other.IsValid.Returns(true);
            owner.Entity.Returns(tank);
            entities.GetPossessedEntity().Returns(other);

            OpticGlassesBehaviour first = new OpticGlassesBehaviour(entities, zoom);
            OpticGlassesBehaviour second = new OpticGlassesBehaviour(entities, zoom);

            first.Initialize(owner, null);
            second.Initialize(owner, null);
            first.OnPickup();
            second.OnPickup();

            zoom.DidNotReceive().ZoomOut();

            entities.Changed += Raise.Event<PossessedEntityChanged>(other, tank);
            entities.Changed += Raise.Event<PossessedEntityChanged>(tank, tank);

            zoom.Received(2).ZoomOut();

            entities.Changed += Raise.Event<PossessedEntityChanged>(tank, other);

            zoom.Received(2).ZoomIn();

            entities.Changed += Raise.Event<PossessedEntityChanged>(other, tank);
            first.OnDestroy();
            second.OnDestroy();
            entities.Changed += Raise.Event<PossessedEntityChanged>(other, tank);

            zoom.Received(4).ZoomOut();
            zoom.Received(4).ZoomIn();
        }

        [Test]
        public void PickupWhilePossessed_ZoomsImmediatelyAndRestoresOnDestroy()
        {
            IClientEntityService entities = Substitute.For<IClientEntityService>();
            ICameraZoomService zoom = Substitute.For<ICameraZoomService>();
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            IEntityBehaviour tank = Substitute.For<IEntityBehaviour>();

            tank.IsValid.Returns(true);
            owner.Entity.Returns(tank);
            entities.GetPossessedEntity().Returns(tank);

            OpticGlassesBehaviour glasses = new OpticGlassesBehaviour(entities, zoom);

            glasses.Initialize(owner, null);
            glasses.OnPickup();

            zoom.Received(1).ZoomOut();

            glasses.OnDestroy();

            zoom.Received(1).ZoomIn();
        }
    }
}
