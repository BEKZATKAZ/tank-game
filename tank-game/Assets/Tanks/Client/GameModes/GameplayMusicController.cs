using Cysharp.Threading.Tasks;
using System;
using Tanks.Audio;
using Tanks.Client.Bootstrap;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.GameModes;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Client.GameModes
{
    public sealed class GameplayMusicController :
        MonoBehaviour,
        IMessageHandler<Died>,
        IMessageHandler<RoundEnded>,
        IMessageHandler<TilemapGenerated>,
        IMessageHandler<GameStartedFromClient>
    {
        [SerializeField] private string[] _musicPaths;

        private IAudioFactory _audioFactory;
        private IMessageBus _bus;
        private IAudioInstance _music;
        private IStressService _stress;
        private int _currentMusicIndex = -1;
        private int _roundVersion;
        private bool _acceptDeathStress;

        [Inject]
        public void Inject(IAudioFactory audioFactory, IMessageBus bus, IStressService stress)
        {
            _audioFactory = audioFactory;
            _bus = bus;
            _stress = stress;

            _bus.RegisterHandler<Died>(this);
            _bus.RegisterHandler<RoundEnded>(this);
            _bus.RegisterHandler<TilemapGenerated>(this);
            _bus.RegisterHandler<GameStartedFromClient>(this);
        }

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            if (_currentMusicIndex >= 0) return;

            // Sync music
            var random = new Unity.Mathematics.Random(message.Settings.Seed);

            for (int i = _musicPaths.Length - 1; i > 0; i--)
            {
                int j = random.NextInt(i + 1);
                (_musicPaths[i], _musicPaths[j]) = (_musicPaths[j], _musicPaths[i]);
            }
        }

        public async void Handle(GameStartedFromClient message, IMessageSender sender)
        {
            _stress.ResetStress();
            _acceptDeathStress = true;

            // Play only at the beginning of the first round
            if (_music != null) return;

            await UniTask.Delay(TimeSpan.FromSeconds(message.AdaptedStartDelaySeconds));
            PlayNext();
        }

        public async void Handle(Died message, IMessageSender sender)
        {
            if (_acceptDeathStress == false) return;

            // Discard non-player entities
            if (message.Target.GetBehaviour<ITeamParticipantBehaviour>() is null) return;

            int roundVersion = _roundVersion;

            // Let player objects destroy before processing
            await UniTask.DelayFrame(2);

            if (roundVersion != _roundVersion) return;

            var allClients = NetworkManager.Singleton.ConnectedClients;
            int totalClientCount = allClients.Count - 1;

            _stress.AddStress((1f / totalClientCount) + 0.01f);
        }

        public void Handle(RoundEnded message, IMessageSender sender)
        {
            _acceptDeathStress = false;
            _roundVersion++;
            DisposeMusic();
            PlayNext();
        }

        private void PlayNext()
        {
            if (_currentMusicIndex < 0) _currentMusicIndex = 0;

            _music = _audioFactory.CreateInstance(_musicPaths[_currentMusicIndex]);
            _currentMusicIndex = ++_currentMusicIndex % _musicPaths.Length;

            _stress.ResetStress();
            _music.SetParameter("Stress", _stress.Stress);
            _music.Play();
        }

        private void DisposeMusic()
        {
            _music?.Stop();
            _music?.Dispose();
            _music = null;
        }

        private void Update()
        {
            _music?.SetParameter("Stress", _stress.Stress);
        }

        private void OnDestroy()
        {
            _bus?.UnregisterHandler<Died>(this);
            _bus?.UnregisterHandler<RoundEnded>(this);
            _bus?.UnregisterHandler<TilemapGenerated>(this);
            _bus?.UnregisterHandler<GameStartedFromClient>(this);

            DisposeMusic();
        }
    }
}
