using NSubstitute;
using NUnit.Framework;
using System.Collections;
using Tanks.Audio;
using Tanks.Client.Bootstrap;
using Tanks.Client.GameModes;
using Tanks.Editor.TestHelpers;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.GameModes;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using UnityEngine;
using UnityEngine.TestTools;

namespace Tanks.Client.Tests.Runtime
{
    public sealed class GameplayMusicControllerTests
    {
        private GameObject _gameObject;
        private GameplayMusicController _controller;
        private StressService _stress;
        private Died _playerDied;

        [SetUp]
        public void SetUp()
        {
            IAudioFactory audioFactory = Substitute.For<IAudioFactory>();
            IAudioInstance music = Substitute.For<IAudioInstance>();
            IMessageBus bus = Substitute.For<IMessageBus>();
            IEntityBehaviour player = Substitute.For<IEntityBehaviour>();
            ITeamParticipantBehaviour participant =
                Substitute.For<ITeamParticipantBehaviour>();

            audioFactory.CreateInstance(Arg.Any<string>()).Returns(music);
            player.GetBehaviour<ITeamParticipantBehaviour>().Returns(participant);

            _stress = new StressService();
            _playerDied = new Died { Target = player };
            _gameObject = new GameObject();

            _controller = _gameObject.AddComponent<GameplayMusicController>();
            _controller.SetPrivateField("_musicPaths", new string[] { "test-track" });
            _controller.Inject(audioFactory, bus, _stress);

            // Put music in progress before opening the round under test.
            _controller.Handle(new RoundEnded(), null);
            _controller.Handle(new GameStartedFromClient(), null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }

        [UnityTest]
        public IEnumerator RoundEnded_BeforePlayerDeath_KeepsStressAtZero()
        {
            _controller.Handle(new RoundEnded(), null);
            _controller.Handle(_playerDied, null);

            yield return WaitForDeathProcessing();

            Assert.That(_stress.Stress, Is.Zero);
        }

        [UnityTest]
        public IEnumerator RoundEnded_WithPendingPlayerDeath_KeepsStressAtZero()
        {
            _controller.Handle(_playerDied, null);
            _controller.Handle(new RoundEnded(), null);

            yield return WaitForDeathProcessing();

            Assert.That(_stress.Stress, Is.Zero);
        }

        private static IEnumerator WaitForDeathProcessing()
        {
            // Allow the death handler's two-frame continuation to run.
            yield return null;
            yield return null;
            yield return null;
        }
    }
}
