using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Items.OnPickup;
using Tanks.Client.Rendering;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tanks.Client.Tests.Items
{
    public sealed class OpticGlassesTests
    {
        [Test]
        public void Copies_ToggleOnlyWhileTheirOwnerIsPossessed()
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

            zoom.DidNotReceive().ToggleZoom();

            entities.Changed += Raise.Event<PossessedEntityChanged>(other, tank);
            entities.Changed += Raise.Event<PossessedEntityChanged>(tank, tank);

            zoom.Received(2).ToggleZoom();

            entities.Changed += Raise.Event<PossessedEntityChanged>(tank, other);

            zoom.Received(4).ToggleZoom();

            entities.Changed += Raise.Event<PossessedEntityChanged>(other, tank);
            first.OnDestroy();
            second.OnDestroy();
            entities.Changed += Raise.Event<PossessedEntityChanged>(other, tank);

            zoom.Received(8).ToggleZoom();
        }

        [TestCase(CameraMode.Classic)]
        [TestCase(CameraMode.Wide)]
        public void ConsecutivePickups_AlternateFromStartingMode(CameraMode mode)
        {
            IClientEntityService entities = Substitute.For<IClientEntityService>();
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            IEntityBehaviour tank = Substitute.For<IEntityBehaviour>();
            ICameraMainService main = Substitute.For<ICameraMainService>();

            tank.IsValid.Returns(true);
            owner.Entity.Returns(tank);
            entities.GetPossessedEntity().Returns(tank);

            GameObject cameraObject = new GameObject(
                "Camera", typeof(Camera), typeof(PixelPerfectCamera));

            try
            {
                Camera camera = cameraObject.GetComponent<Camera>();
                PixelPerfectCamera pixelCamera =
                    cameraObject.GetComponent<PixelPerfectCamera>();
                UnityCameraZoomService zoom =
                    cameraObject.AddComponent<UnityCameraZoomService>();

                main.Get().Returns(new UnityCamera(camera));
                zoom.Construct(main);

                int classicWidth = pixelCamera.refResolutionX;
                OpticGlassesBehaviour first = new OpticGlassesBehaviour(entities, zoom);
                OpticGlassesBehaviour second = new OpticGlassesBehaviour(entities, zoom);
                OpticGlassesBehaviour third = new OpticGlassesBehaviour(entities, zoom);

                first.Initialize(owner, null);
                second.Initialize(owner, null);
                third.Initialize(owner, null);

                zoom.SetStartingMode(CameraMode.Wide);
                int wideWidth = pixelCamera.refResolutionX;

                Assert.That(wideWidth, Is.GreaterThan(classicWidth));

                int startingWidth = mode == CameraMode.Wide ? wideWidth : classicWidth;
                int toggledWidth = mode == CameraMode.Wide ? classicWidth : wideWidth;

                zoom.SetStartingMode(mode);
                Assert.That(pixelCamera.refResolutionX, Is.EqualTo(startingWidth));

                first.OnPickup();
                Assert.That(pixelCamera.refResolutionX, Is.EqualTo(toggledWidth));

                second.OnPickup();
                Assert.That(pixelCamera.refResolutionX, Is.EqualTo(startingWidth));

                third.OnPickup();
                Assert.That(pixelCamera.refResolutionX, Is.EqualTo(toggledWidth));

                first.OnDestroy();
                second.OnDestroy();
                third.OnDestroy();
                Assert.That(pixelCamera.refResolutionX, Is.EqualTo(startingWidth));
            }
            finally
            {
                Object.DestroyImmediate(cameraObject);
            }
        }
    }
}
