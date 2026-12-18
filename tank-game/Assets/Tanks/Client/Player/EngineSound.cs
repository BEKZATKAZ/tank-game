using Tanks.Audio;
using Tanks.Client.Entities;
using Tanks.Client.Rendering;
using Tanks.Core.Helpers;
using Tanks.Shared;
using Tanks.Shared.Driving;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Input;
using Unity.Mathematics;

namespace Tanks.Client.Player
{
    public sealed class EngineSound : NetworkComponent<ITankDriveBehaviour>
    {
        public EngineSound(
            IAudioFactory audioFactory,
            ICameraMainService cameraService,
            IClientEntityService clientEntityService)
        {
            _audioFactory = audioFactory;
            _cameraService = cameraService;
            _clientEntityService = clientEntityService;
            _clientEntityService.Changed += OnPossessedChanged;
        }

        private readonly IAudioFactory _audioFactory;
        private readonly ICameraMainService _cameraService;
        private readonly IClientEntityService _clientEntityService;

        private IInputProviderComponent<ManualDriveInput> _input;
        private IEffectOwnerBehaviour _effectOwner;
        private IAudioInstance _instance;

        private float2 _lastPosition;
        private PositiveFloatOrZero _intensity;

        protected override void OnDestroy()
        {
            _clientEntityService.Changed -= OnPossessedChanged;
            if (_instance is null) return;

            _instance.Stop(fadeOut: true);
            _instance.Dispose();
        }

        protected override void OnInitialize()
        {
            _input = Behaviour.GetBehaviour<IInputProviderComponent<ManualDriveInput>>();
            _effectOwner = Behaviour.GetBehaviour<IEffectOwnerBehaviour>();

            _instance = _audioFactory.CreateInstance("event:/SFX/Engine/Engine_Default");
            _instance.SetVolume(0.5f);

            OnPossessedChanged(null, null);
            _instance.Play();
        }

        protected override void OnUpdate(float deltaTime)
        {
            PositiveFloatOrZero target;
            float speed = 2;

            if (Behaviour.IsOwner)
            {
                ManualDriveInput input = _input.Read();
                target = math.max(math.abs(input.Throttle), math.length(input.Direction));
            }
            else
            {
                float2 currentPosition = Transform.WorldPosition;
                float distance = math.distance(currentPosition, _lastPosition);

                target = distance > deltaTime * 2 ? 1 : 0;
                _lastPosition = currentPosition;
            }

            _intensity = math.lerp(_intensity, target, math.saturate(deltaTime * speed));
            _instance.SetParameter("EngineIntensity", _intensity);

            bool isFrozen = _effectOwner.Effects.ContainsKey(EffectType.Frozen);
            _instance.SetVolume(isFrozen ? 0 : 0.5f);
        }

        private void OnPossessedChanged(IEntityBehaviour previous, IEntityBehaviour current)
        {
            IEntityBehaviour entity = Behaviour.GetBehaviour<IEntityBehaviour>();

            _instance?.AttachTo(entity.IsPossessed
                ? _cameraService.Get().BodyTransform
                : Transform);
        }
    }
}
