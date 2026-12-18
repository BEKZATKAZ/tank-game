using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Input;
using Tanks.Client.Player;
using Tanks.Client.Rendering;
using Tanks.Shared.Adapters;
using Tanks.Shared.Driving;
using Tanks.Shared.Input;
using Unity.Mathematics;

namespace Tanks.Client.Tests.Player
{
    public class PlayerTurretTests
    {
        private IInputProviderComponent<TurretInput> _input;
        private IInputService<TurretInput> _inputService;
        private ICamera _mainCamera;
        private PlayerTurret _component;

        [SetUp]
        public void Setup()
        {
            _input = Substitute.For<IInputProviderComponent<TurretInput>>();
            _mainCamera = Substitute.For<ICamera>();
            ICameraMainService cameraService = Substitute.For<ICameraMainService>();
            ITankTurretBehaviour behaviour = Substitute.For<ITankTurretBehaviour>();
            ITransform transform = Substitute.For<ITransform>();

            _inputService = Substitute.For<IInputService<TurretInput>>();
            _inputService.IsEnabled.Returns(true);
            cameraService.Get().Returns(_mainCamera);
            behaviour.IsLocalPlayer.Returns(true);
            behaviour.Transform.Returns(transform);

            behaviour.GetBehaviour<IInputProviderComponent<TurretInput>>()
                .Returns(_input);

            _component = new PlayerTurret(cameraService, _inputService);

            _component.Initialize(behaviour);
        }

        [Test]
        public void Initialize_WithoutInputProvider_DisablesTurret()
        {
            ITankTurretBehaviour behaviour = Substitute.For<ITankTurretBehaviour>();
            ICameraMainService cameraService = Substitute.For<ICameraMainService>();

            behaviour.IsLocalPlayer.Returns(true);

            behaviour.GetBehaviour<IInputProviderComponent<TurretInput>>()
                .Returns((IInputProviderComponent<TurretInput>)null);

            PlayerTurret component = new PlayerTurret(cameraService, _inputService);

            component.Initialize(behaviour);

            Assert.False(component.IsEnabled);
        }

        [TestCase(0.5f, 0)]
        [TestCase(1.5f, 20)]
        [TestCase(10, 1)]
        public void WithPointer_CalculatesDirectionFromCamera(float playerX, float playerY)
        {
            float2 pointerPosition = new float2(1280, 720);
            float2 worldPoint = new float2(5, 0);

            float2 playerPosition = new float2(playerX, playerY);
            float2 expectedDirection = math.normalizesafe(worldPoint - playerPosition);

            _component.Transform.WorldPosition.Returns(playerPosition);
            _mainCamera.ScreenToWorldPoint(pointerPosition).Returns(worldPoint);

            _input.CurrentScheme.Returns(InputScheme.KeyboardAndMouse);
            _input.Read().Returns(new TurretInput { PointerPosition = pointerPosition });

            _component.Update(0.01f);
            _component.Behaviour.Received(1).Tick(expectedDirection, 0.01f);
        }

        [TestCase(1, 0)]
        [TestCase(-1, 0)]
        [TestCase(0, 1)]
        [TestCase(0, -1)]
        [TestCase(1, 1)]
        [TestCase(-1, 1)]
        [TestCase(1, -1)]
        [TestCase(-1, -1)]
        [TestCase(0.3f, 0.4f)]
        [TestCase(0.101f, 0)]
        public void WithJoystick_CalculatesDirectionFromInput(float x, float y)
        {
            float2 input = new float2(x, y);
            float2 direction = math.normalizesafe(input);

            _input.CurrentScheme.Returns(InputScheme.Gamepad);
            _input.Read().Returns(new TurretInput { LookAtDirection = input });

            _component.Update(0.01f);
            _component.Behaviour.Received(1).Tick(direction, 0.01f);

            _input.Read().Returns(new TurretInput { LookAtDirection = float2.zero });
            _component.Behaviour.ClearReceivedCalls();

            // When the joystick is untouched, keep the last direction
            _component.Update(0.01f);
            _component.Behaviour.Received(1).Tick(direction, 0.01f);
        }

        [TestCase(0, 0)]
        [TestCase(0.099f, 0)]
        [TestCase(0.1f, 0)]
        [TestCase(-0.1f, 0)]
        [TestCase(0, 0.1f)]
        [TestCase(0.06f, 0.06f)]
        public void WithJoystick_InsideDeadZone_KeepsLastDirection(float x, float y)
        {
            float2 direction = new float2(0, -1);

            _input.CurrentScheme.Returns(InputScheme.Gamepad);
            _input.Read().Returns(new TurretInput { LookAtDirection = direction });
            _component.Update(0.01f);

            _input.Read().Returns(new TurretInput { LookAtDirection = new float2(x, y) });
            _component.Behaviour.ClearReceivedCalls();

            _component.Update(0.01f);

            _component.Behaviour.Received(1).Tick(direction, 0.01f);
        }

        [Test]
        public void DisabledMouseInputDoesNotTurnTurret()
        {
            _input.CurrentScheme.Returns(InputScheme.KeyboardAndMouse);
            _inputService.IsEnabled.Returns(false);

            _component.Update(0.01f);

            _mainCamera.DidNotReceive().ScreenToWorldPoint(Arg.Any<float2>());
            _component.Behaviour.DidNotReceive().Tick(
                Arg.Any<float2>(), Arg.Any<float>());
        }

        [Test]
        public void WithJoystick_InitiallyNeutral_DoesNotRequestRotation()
        {
            _input.CurrentScheme.Returns(InputScheme.Gamepad);
            _input.Read().Returns(new TurretInput { LookAtDirection = float2.zero });

            _component.Update(0.01f);

            _component.Behaviour.Received(1).Tick(float2.zero, 0.01f);
        }
    }
}
