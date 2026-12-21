using Cysharp.Threading.Tasks;
using NaughtyAttributes;
using LitMotion;
using System;
using Tanks.Audio;
using Tanks.Client.Entities.Health;
using Tanks.Client.Rendering;
using Tanks.Client.Visuals;
using Tanks.Shared;
using Tanks.Shared.Adapters;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using UnityEngine;
using VContainer;
using System.Collections.Generic;

namespace Tanks.Client.Entities.Runtime
{
    [RequireComponent(typeof(HealthBehaviour), typeof(EffectOwnerBehaviour))]
    public sealed class EntityVisuals :
        MonoBehaviour,
        INetworkMessageHandler<HealthChangedFromServer>,
        INetworkMessageHandler<HealthChangedFromPrediction>
    {
        [Expandable]
        [Required]
        [SerializeField]
        private EntityVisualConfig _config;

        [SerializeField] private ParticleSystem _customHitParticle;
        [SerializeField] private ParticleSystem _customDestroyParticle;
        [SerializeField] private Renderer[] _bodySprites;

        private readonly Dictionary<Renderer, MaterialPropertyBlock> _propertyBlocks = new();
        private EffectVisualState[] _effectVisuals = Array.Empty<EffectVisualState>();

        private IHealthBehaviour _health;
        private IEffectOwnerBehaviour _effectOwner;

        private IVisualService _visualService;
        private IAudioPlayer _audioPlayer;
        private IClientEntityService _entityService;
        private ICameraMainService _cameraMain;
        private ICameraShakeService _cameraShake;
        private bool _hasPredictedDestroy;
        private float _lastHitTime;

        private ITransform _hitParticleTransform;
        private ITransform _destroyParticleTransform;
        private IAudioInstance _hitSound;

        [Inject]
        public void Construct(
            IVisualService visualService,
            IAudioPlayer audioPlayer,
            IAudioFactory audioFactory,
            IClientEntityService entityService,
            ICameraMainService cameraMain,
            ICameraShakeService shakeService)
        {
            _visualService = visualService;
            _audioPlayer = audioPlayer;
            _entityService = entityService;
            _cameraMain = cameraMain;
            _cameraShake = shakeService;

            if (string.IsNullOrWhiteSpace(_config.HitSoundPath)) return;
            _hitSound = audioFactory.CreateInstance(_config.HitSoundPath);
        }

        public void Handle(HealthChangedFromServer message)
        {
            if (message.AuthoritativeState.Current > 0) return;
            if (_hasPredictedDestroy) return;

            PredictDestroy(message.Target, message.From);
        }

        public void Handle(HealthChangedFromPrediction message)
        {
            // Discard heals and reduntant updates
            if (message.OldState.Current <= message.NewState.Current) return;

            FlashSpritesAsync(message).Forget();
            ShowDamagePreviewText(message);

            if (message.NewState.Current <= 0 && _config.AllowDestroyPrediction)
            {
                _hasPredictedDestroy = true;
                PredictDestroy(message.Target, message.From);
                return;
            }

            PlayHitVisuals();
        }

        private void PlayHitVisuals()
        {
            if (_hitSound != null)
            {
                _hitSound.AttachTo(_health.Entity.IsPossessed
                    ? _cameraMain.Get().ShakeTransform
                    : _health.Transform);

                _hitSound.Play();
            }

            if (_config.HitVisualType != VisualType.None)
            {
                _visualService
                    .Play<ParticleSystem>(_config.DestoryVisualType, _health.Transform.WorldPosition)
                    .Play(true);
            }

            if (_customHitParticle) _customHitParticle.Play(true);
        }

        private void ShowDamagePreviewText(HealthChangedFromPrediction message)
        {
            if (_health.Entity.IsPossessed) return;

            int previous = message.OldState.Current;
            int current = message.NewState.Current;

            DamagePreviewText text = _visualService.Play<DamagePreviewText>(VisualType.DamageText);
            text.Initialize(previous - current, message.NewState, _health.Transform);
            text.Animate();
        }

        private async UniTaskVoid FlashSpritesAsync(HealthChangedFromPrediction message)
        {
            if (_bodySprites is not { Length: > 0 }) return;

            float currentTime = Time.time;
            _lastHitTime = currentTime;

            foreach ((Renderer renderer, MaterialPropertyBlock block) in _propertyBlocks)
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat("_HitAlpha", 1);
                renderer.SetPropertyBlock(block);
            }

            bool isLocalPlayer = message.Target.IsPossessed;
            bool isFromLocalPlayer = message.From?.IsPossessed ?? false;

            if (_health.OwnerClientId > 0 && (isLocalPlayer || isFromLocalPlayer))
            {
                _cameraShake.AddShake(new CameraImpulse(
                    position: _health.Transform.WorldPosition,
                    amplitude: 0.8f,
                    frequency: 4,
                    radius: isLocalPlayer ? 1000 : isFromLocalPlayer ? 20 : 5,
                    duration: 0.9f));
            }

            await UniTask.Delay(50);

            // Prevent conflicts if other damage is taken
            if (currentTime != _lastHitTime) return;

            // Prevent effect from applying when the entity is destroyed
            if (this == false) return;

            foreach ((Renderer renderer, MaterialPropertyBlock block) in _propertyBlocks)
            {
                renderer.GetPropertyBlock(block);
                block.SetFloat("_HitAlpha", 0);
                renderer.SetPropertyBlock(block);
            }
        }

        private void PredictDestroy(IEntityBehaviour target, IEntityBehaviour from)
        {
            IEntityBehaviour localPlayer = _entityService.GetPossessedEntity();

            bool isLocalPlayer = target == localPlayer;
            bool isFromLocalPlayer = from == localPlayer;

            if (_health.OwnerClientId > 0 && (isLocalPlayer || isFromLocalPlayer))
            {
                _cameraShake.AddShake(new CameraImpulse(
                    position: _health.Transform.WorldPosition,
                    amplitude: 3,
                    frequency: 1.5f,
                    radius: isLocalPlayer ? 1000 : isFromLocalPlayer ? 40 : 10,
                    duration: 3));

                _cameraShake.AddShake(new CameraImpulse(
                    position: _health.Transform.WorldPosition,
                    amplitude: 0.4f,
                    frequency: 30,
                    radius: isLocalPlayer ? 1000 : isFromLocalPlayer ? 20 : 5,
                    duration: 1.2f));
            }

            string path;

            if (isLocalPlayer) path = _config.DestroyBySelfSoundPath;
            else if (isFromLocalPlayer) path = _config.DestroyByPlayerSoundPath;
            else path = _config.DestroyByOtherSoundPath;

            if (string.IsNullOrWhiteSpace(path) == false)
            {
                // Playback from the main camera if the local player watches this entity
                if (_health.Entity.IsPossessed)
                {
                    _audioPlayer.PlayOneShotAttached(path, _health.Transform, useDefault: true);
                }
                else
                {
                    _audioPlayer.PlayOneShot(path, _health.Transform.WorldPosition);
                }
            }

            if (_config.DestoryVisualType != VisualType.None)
            {
                _visualService
                    .Play<ParticleSystem>(_config.DestoryVisualType, _health.Transform.WorldPosition)
                    .Play(true);
            }

            if (_customDestroyParticle) _customDestroyParticle.Play(true);
        }

        private void Awake()
        {
            if (_customHitParticle)
            {
                _hitParticleTransform = new UnityTransform(_customHitParticle.transform);
                _hitParticleTransform.SetParent(null);
            }

            if (_customDestroyParticle)
            {
                _destroyParticleTransform = new UnityTransform(_customDestroyParticle.transform);
                _destroyParticleTransform.SetParent(null);
            }

            _health = GetComponent<HealthBehaviour>();
            _effectOwner = GetComponent<EffectOwnerBehaviour>();

            _health.RegisterMessageHandler<HealthChangedFromPrediction>(this);
            _health.RegisterMessageHandler<HealthChangedFromServer>(this);
        }

        private void Start()
        {
            EffectVisualSettings[] effects = _config.Effects;
            _effectVisuals = new EffectVisualState[effects.Length];

            for (int i = 0; i < effects.Length; i++)
            {
                _effectVisuals[i] = new EffectVisualState(effects[i]);
            }

            foreach (Renderer renderer in _bodySprites)
            {
                _propertyBlocks[renderer] = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(_propertyBlocks[renderer]);
            }
        }

        private void LateUpdate()
        {
            if (_hitParticleTransform != null)
            {
                _hitParticleTransform.WorldPosition = _health.Transform.WorldPosition;
            }

            if (_destroyParticleTransform != null)
            {
                _destroyParticleTransform.WorldPosition = _health.Transform.WorldPosition;
            }

            foreach (EffectVisualState effect in _effectVisuals)
            {
                effect.Update(_effectOwner.Effects.ContainsKey(effect.Type));
            }

            ApplyEffectIntensities();
        }

        private void ApplyEffectIntensities()
        {
            if (_bodySprites is null) return;

            foreach ((Renderer renderer, MaterialPropertyBlock block) in _propertyBlocks)
            {
                if (renderer == false) continue;

                foreach (EffectVisualState effect in _effectVisuals)
                {
                    if (renderer.sharedMaterial.HasProperty(effect.PropertyId) == false) continue;
                    renderer.GetPropertyBlock(block);

                    block.SetFloat(effect.PropertyId, effect.Intensity);
                    renderer.SetPropertyBlock(block);
                }
            }
        }

        private void OnDisable()
        {
            foreach (EffectVisualState effect in _effectVisuals) effect.Reset();
            ApplyEffectIntensities();
        }

        private void OnDestroy()
        {
            foreach (EffectVisualState effect in _effectVisuals) effect.Reset();
            _hitSound?.Dispose();
        }

        private sealed class EffectVisualState
        {
            public EffectVisualState(EffectVisualSettings settings)
            {
                _settings = settings;
                PropertyId = Shader.PropertyToID(settings.ShaderProperty);
            }

            public EffectType Type => _settings.Type;
            public int PropertyId { get; }
            public float Intensity { get; private set; }

            private readonly EffectVisualSettings _settings;
            private bool _isActive;
            private MotionHandle _fade;

            public void Update(bool isActive)
            {
                if (_isActive == isActive) return;
                _isActive = isActive;
                _fade.TryCancel();

                float duration = isActive ? _settings.FadeInDuration : _settings.FadeOutDuration;
                _fade = LMotion.Create(Intensity, isActive ? 1f : 0f, duration)
                    .WithEase(Ease.OutSine)
                    .Bind(value => Intensity = value);
            }

            public void Reset()
            {
                _fade.TryCancel();
                _isActive = false;
                Intensity = 0;
            }
        }
    }
}
