using Tanks.Client.Entities;
using Tanks.Client.Input.Bindings;
using Tanks.Core.Settings;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Tanks.Client.Input
{
    public sealed class ManualMovementInputService : InputServiceBase<ManualDriveInput>
    {
        public ManualMovementInputService(
            ISettingsService settings,
            IClientEntityService entities,
            IControlBindingService bindings) : base(bindings)
        {
            _settings = settings;
            _entities = entities;
            _settings.Bind(PlayerSetting.ControlsMode, OnModeChanged);
        }

        private bool CanDrive => IsEnabled && _entities.GetPossessedEntity() is
        {
            IsValid: true,
            IsLocalPlayer: true
        };

        private readonly ISettingsService _settings;
        private readonly IClientEntityService _entities;
        private ControlsMode _mode;

        public override ManualDriveInput Read()
        {
            if (CanDrive == false) return default;

            if (_mode == ControlsMode.Classic)
            {
                return new ManualDriveInput
                {
                    Throttle = Controls.ManualMovement.Throttle.ReadValue<float>(),
                    Steering = Controls.ManualMovement.Steering.ReadValue<float>()
                };
            }

            if (Controls.ModernMovement.ToggleReverse.IsPressed())
            {
                IEntityBehaviour entity = _entities.GetPossessedEntity();
                IHealthBehaviour health = entity.GetBehaviour<IHealthBehaviour>();

                if (health != null && health.ServerState.Value.Current <= 0) return default;
                return new ManualDriveInput { IsModern = true, Reverse = true };
            }

            InputAction simplifiedDirection = Controls.ModernMovement.Direction;
            InputAction simplifiedTurnInPlace = Controls.ModernMovement.TurnInPlace;

            return new ManualDriveInput
            {
                IsModern = true,
                Direction = Vector2.ClampMagnitude(simplifiedDirection.ReadValue<Vector2>(), 1),
                TurnInPlace = simplifiedTurnInPlace.IsPressed()
            };
        }

        public override void Dispose()
        {
            _settings.Unbind(PlayerSetting.ControlsMode, OnModeChanged);
            base.Dispose();
        }

        private void OnModeChanged(int value)
        {
            _mode = (ControlsMode)value;
        }
    }
}
