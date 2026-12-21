using Cysharp.Threading.Tasks;
using LitMotion;
using NaughtyAttributes;
using System;
using Tanks.Audio;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VContainer;

namespace Tanks.Client.Entities
{
    [Serializable]
    public sealed class SpeakerSprites
    {
        public Sprite Idle;
        public Sprite Playing;
        public Color Color;
    }

    [RequireComponent(typeof(SpawnableEntity), typeof(EffectOwnerBehaviour))]
    public sealed class SpeakerEntity : MonoBehaviour, IMessageHandler<WeaponUsed>
    {
        [SerializeField, Range(0, 2)] private float _delaySeconds = 0.4f;
        [SerializeField, Required] private Light2D _light;
        [SerializeField, Required] private SpriteRenderer _renderer;
        [SerializeField, Required] private SpriteRenderer _animation;

        [SerializeField] private SpeakerSprites _friendly;
        [SerializeField] private SpeakerSprites _hostile;

        private ITeamBehaviourService _teamService;
        private IAudioPlayer _audioPlayer;
        private IMessageBus _bus;

        private IEffectOwnerBehaviour _effectOwner;
        private SpawnableEntity _entity;
        private SpeakerSprites _sprites;
        private MotionHandle _startingAnimation;
        private float _lastPlayTime = float.NegativeInfinity;

        [Inject]
        public void Construct(
            ITeamBehaviourService teamService,
            IAudioPlayer audioPlayer,
            IMessageBus bus)
        {
            _teamService = teamService;
            _audioPlayer = audioPlayer;
            if (_bus == bus) return;

            _bus?.UnregisterHandler<WeaponUsed>(this);
            _bus = bus;
            _bus.RegisterHandler<WeaponUsed>(this);
        }

        public async void Handle(WeaponUsed message, IMessageSender sender)
        {
            if (_entity.SpawnedBy is null || message.Owner.Entity != _entity.SpawnedBy)
            {
                return;
            }

            string name = message.Weapon.Value.Name;

            bool cancelled = await UniTask.Delay(
                TimeSpan.FromSeconds(_delaySeconds),
                cancellationToken: destroyCancellationToken).SuppressCancellationThrow();

            if (cancelled || this == false) return;

            // Cannot play while frozen
            if (_effectOwner.Effects.ContainsKey(EffectType.Frozen)) return;

            _startingAnimation.TryComplete();
            _audioPlayer.PlayOneShotAttached($"event:/SFX/Weapons/{name}/Fire", _entity.Transform);
            _lastPlayTime = Time.time;
        }

        private void OnDestroy()
        {
            _bus?.UnregisterHandler<WeaponUsed>(this);
        }

        private void Awake()
        {
            _entity = GetComponent<SpawnableEntity>();
            _effectOwner = GetComponent<EffectOwnerBehaviour>();

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            _animation.GetPropertyBlock(block);

            _startingAnimation = LMotion
                .Create(0f, 1f, duration: 0.95f)
                .WithOnComplete(() =>
                {
                    if (_animation) _animation.enabled = false;
                    if (_light) _light.intensity = 1;
                })
                .Bind(h =>
                {
                    if (_animation)
                    {
                        block.SetFloat("_SpeakerHue", h);
                        _animation.SetPropertyBlock(block);
                    }

                    if (_light) _light.intensity = math.lerp(5, 1, h);
                });
        }

        private void LateUpdate()
        {
            if (_sprites is null)
            {
                if (_entity.SpawnedBy is not { IsValid: true }) return;

                if (_teamService is null || NetworkManager.Singleton == null) return;

                Team ownerTeam = _entity.SpawnedBy
                    .GetBehaviour<ITeamParticipantBehaviour>()?.BelongsTo;

                bool friendly = _entity.SpawnedBy.IsOwner ||
                    (ownerTeam != null && _teamService.TryGetTeamByPlayerId(
                        NetworkManager.Singleton.LocalClientId, out Team localTeam) &&
                        localTeam.Id == ownerTeam.Id);

                _sprites = friendly ? _friendly : _hostile;
                _light.color = _sprites.Color;
            }

            bool isPlaying = Time.time - _lastPlayTime < 0.5f;

            _light.intensity = isPlaying ? 2 : 1;
            _renderer.color = isPlaying ? Color.white : new Color(0.85f, 0.85f, 0.85f);
            _renderer.sprite = isPlaying ? _sprites.Playing : _sprites.Idle;
        }
    }
}
