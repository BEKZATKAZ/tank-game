using System;
using Tanks.Client.Entities;
using Tanks.Client.Rendering;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Tanks.Utils;
using UnityEngine;

namespace Tanks.UI.Gameplay.PlayerStats
{
    public sealed class PlayerAmmoViewModel : IViewModel, IDisposable
    {
        public PlayerAmmoViewModel(
            IClientEntityService clientEntityService,
            ICameraMainService camera)
        {
            _clientEntityService = clientEntityService;
            _camera = camera;
            _clientEntityService.Changed += OnPossessed;

            OnPossessed(null, _clientEntityService.GetPossessedEntity());
        }

        public IReadOnlyBindableProperty<(ushort Current, ushort Max)> Ammo => _ammo;
        public Vector2? ScreenPosition { get; private set; }
        public string SpectatorName { get; private set; } = "";

        private readonly IClientEntityService _clientEntityService;
        private readonly ICameraMainService _camera;
        private readonly BindableProperty<(ushort Current, ushort Max)> _ammo =
            new BindableProperty<(ushort Current, ushort Max)>();

        private IEntityBehaviour _player;
        private IWeaponHolderBehaviour _weaponHolder;

        public void Dispose()
        {
            _clientEntityService.Changed -= OnPossessed;
        }

        public void Update()
        {
            IReadOnlyAmmo ammo = _player is { IsValid: true }
                ? _weaponHolder?.CurrentWeapon?.Ammo
                : null;

            _ammo.Value = ammo is null ? default : (ammo.Current, ammo.Max);

            ScreenPosition = null;
            SpectatorName = "";

            if (ammo is not { Max: > 0 }) return;

            if (TankOverlayProjection.TryProject(
                _player, _camera.Get(), out Vector2 position) == false)
            {
                return;
            }

            ScreenPosition = position;

            if (_player.IsLocalPlayer == false)
            {
                SpectatorName = _player.GetBehaviour<ITeamParticipantBehaviour>()
                    ?.State?.DisplayName ?? "";
            }
        }

        private void OnPossessed(IEntityBehaviour previous, IEntityBehaviour current)
        {
            _player = current;
            _weaponHolder = current is { IsValid: true }
                ? current.GetBehaviour<IWeaponHolderBehaviour>()
                : null;

            Update();
        }
    }
}
