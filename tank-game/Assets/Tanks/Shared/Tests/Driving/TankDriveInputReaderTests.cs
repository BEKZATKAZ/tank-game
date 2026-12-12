using NSubstitute;
using NUnit.Framework;
using Tanks.Shared.Adapters;
using Tanks.Shared.Driving;
using Tanks.Shared.Input;
using Unity.Mathematics;

namespace Tanks.Shared.Tests.Driving
{
    public sealed class TankDriveInputReaderTests
    {
        private IInputProviderComponent<ManualDriveInput> _input;
        private TankDriveInputReader _component;

        [SetUp]
        public void Setup()
        {
            _input = Substitute.For<IInputProviderComponent<ManualDriveInput>>();
            ITankDriveBehaviour behaviour = Substitute.For<ITankDriveBehaviour>();

            behaviour.IsOwner.Returns(true);
            behaviour.GetBehaviour<IInputProviderComponent<ManualDriveInput>>()
                .Returns(_input);

            _component = new TankDriveInputReader(
                new DirectionalDriveResolverService());

            _component.Initialize(behaviour);
        }

        [Test]
        public void Update_ReadsOnlyWhileTheTankIsOwnedAndTheReaderIsEnabled()
        {
            _component.Behaviour.IsOwner.Returns(false);
            _component.Update(0.02f);

            _input.DidNotReceive().Read();

            _component.Behaviour.IsOwner.Returns(true);
            _component.Update(0.02f);
            _component.IsEnabled = false;
            _component.Update(0.02f);

            _input.Received(1).Read();
            _component.Behaviour.Received(1).Tick(0, 0, 0.02f);
        }

        [TestCase(1, 0)]
        [TestCase(0.5f, 0)]
        [TestCase(0.5f, 1)]
        [TestCase(0.5f, -1)]
        [TestCase(-1, 0)]
        public void SendsDirectlyFromInput(float throttle, float steering)
        {
            ManualDriveInput input = new ManualDriveInput
            {
                Throttle = throttle,
                Steering = steering
            };

            _input.Read().Returns(input);
            _component.Update(0.02f);
            _component.Behaviour.Received(1).Tick(throttle, steering, 0.02f);
        }

        [TestCase(true, false, false)]
        [TestCase(false, false, false)]
        [TestCase(false, true, false)]
        [TestCase(true, true, true)]
        public void ModernCommandsUseDriverTurnRate(
            bool localPlayer,
            bool handbrake,
            bool reverse)
        {
            ITransform transform = Substitute.For<ITransform>();
            ManualDriveInput input = new ManualDriveInput
            {
                IsModern = true,
                Direction = new float2(0.5f, 0.5f),
                TurnInPlace = handbrake,
                Reverse = reverse
            };
            float rate = 150;
            float deltaTime = 0.2f;

            DirectionalDriveResolverService resolver =
                new DirectionalDriveResolverService();

            ManualDriveInput expected = resolver.Resolve(
                input.Direction, 20, handbrake, reverse, deltaTime, rate);

            transform.WorldRotation.Returns(Angle.FromDegrees(20));
            _component.Behaviour.IsLocalPlayer.Returns(localPlayer);
            _component.Behaviour.Transform.Returns(transform);
            _component.Behaviour.TurnRate.Returns(rate);
            _input.Read().Returns(input);

            _component.Update(deltaTime);

            _component.Behaviour.Received(1).Tick(
                expected.Throttle, expected.Steering, deltaTime);
        }
    }
}
