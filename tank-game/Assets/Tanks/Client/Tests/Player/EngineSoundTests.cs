using NSubstitute;
using NUnit.Framework;
using System.Collections.Generic;
using Tanks.Audio;
using Tanks.Client.Entities;
using Tanks.Client.Player;
using Tanks.Client.Rendering;
using Tanks.Shared.Adapters;
using Tanks.Shared.Driving;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Input;
using Unity.Mathematics;

namespace Tanks.Client.Tests.Player
{
    public class EngineSoundTests
    {
        private IInputProviderComponent<ManualDriveInput> _input;
        private IAudioInstance _mockAudioInstance;
        private EngineSound _component;

        [SetUp]
        public void Setup()
        {
            _input = Substitute.For<IInputProviderComponent<ManualDriveInput>>();
            _mockAudioInstance = Substitute.For<IAudioInstance>();
            IAudioFactory audioFactory = Substitute.For<IAudioFactory>();
            ICameraMainService cameraService = Substitute.For<ICameraMainService>();
            IClientEntityService entityService = Substitute.For<IClientEntityService>();
            ITankDriveBehaviour behaviour = Substitute.For<ITankDriveBehaviour>();
            ITransform transform = Substitute.For<ITransform>();
            IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
            IEffectOwnerBehaviour effectOwner = Substitute.For<IEffectOwnerBehaviour>();

            audioFactory.CreateInstance(Arg.Any<string>())
                .Returns(_mockAudioInstance);

            effectOwner.Effects.Returns(new Dictionary<EffectType, EffectEntry>());

            behaviour.Transform.Returns(transform);
            behaviour.GetBehaviour<IEntityBehaviour>().Returns(entity);
            behaviour.GetBehaviour<IEffectOwnerBehaviour>().Returns(effectOwner);

            behaviour.GetBehaviour<IInputProviderComponent<ManualDriveInput>>()
                .Returns(_input);

            _component = new EngineSound(audioFactory, cameraService, entityService);

            _component.Initialize(behaviour);
        }

        [TearDown]
        public void TearDown()
        {
            _component.Destroy();
        }

        [TestCase(0)]
        [TestCase(0.4f)]
        [TestCase(1)]
        [TestCase(-0.9f)]
        [TestCase(-1)]
        public void Throttle_Owner_Accelerates(float throttleInput)
        {
            _component.Behaviour.IsOwner.Returns(true);
            _input.Read().Returns(new ManualDriveInput { Throttle = throttleInput });

            _component.Update(1);

            _mockAudioInstance
                .Received(1)
                .SetParameter(Arg.Any<string>(), math.abs(throttleInput));

            _input.Read().Returns(default(ManualDriveInput));
            _mockAudioInstance.ClearReceivedCalls();

            _component.Update(1);
            _mockAudioInstance.Received(1).SetParameter(Arg.Any<string>(), 0);
        }

        [Test]
        public void Movement_NonOwner_Accelerates()
        {
            _component.Behaviour.IsOwner.Returns(false);
            _component.Transform.WorldPosition.Returns(float2.zero);

            _component.Update(1000);
            _component.Update(1);
            _component.Update(0.1f);

            _mockAudioInstance.Received(3).SetParameter(Arg.Any<string>(), 0);
            _mockAudioInstance.ClearReceivedCalls();

            _component.Transform.WorldPosition.Returns(new float2(10, 1));
            _component.Update(1);

            _mockAudioInstance.Received(1).SetParameter(Arg.Any<string>(), 1);
            _component.Update(1);
            _mockAudioInstance.Received(1).SetParameter(Arg.Any<string>(), 0);
            _input.DidNotReceive().Read();
        }
    }
}
