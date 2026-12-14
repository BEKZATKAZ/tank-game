using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using Tanks.Core;
using Tanks.Core.Lobbies;
using Tanks.Core.Lobbies.Payloads;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Core.Lobbies.Sessions.DTOs;
using Tanks.Localization;
using Tanks.UI.Menus.Dialogs;
using Tanks.Utils;

namespace Tanks.UI.Menus.LobbyRoom
{
    public sealed partial class LobbySettingsViewModel : IViewModel, IDisposable
    {
        public LobbySettingsViewModel(
            ILobbyService service,
            IAuthService auth,
            ISessionSettingsService settings,
            ILocalizationDatabase localization,
            IDialogScreenService dialog)
        {
            _service = service;
            _auth = auth;
            _defaults = settings.DefaultSettings;
            _localization = localization;
            _dialog = dialog;

            _service.CurrentLobbyState.Settings.Bind(OnSettingsChanged);
            _service.CurrentLobbyState.HostId.Bind(OnHostChanged);
            _service.CurrentLobbyState.Status.Bind(OnStatusChanged);
            _service.CurrentLobbyState.Id.Bind(OnLobbyChanged);
            _localization.LocaleChanged += OnLocaleChanged;
        }

        public BindableProperty<IReadOnlyList<LobbySettingOption>> Settings { get; } = new();
        public BindableProperty<bool> CanEdit { get; } = new();

        private readonly ILobbyService _service;
        private readonly IAuthService _auth;
        private readonly ISessionDefaultSettingsConfig _defaults;
        private readonly ILocalizationDatabase _localization;
        private readonly IDialogScreenService _dialog;

        public bool IsSaving { get; private set; }
        internal GameModeType GameMode => _service.CurrentLobbyState.GetGameMode(_defaults);

        private bool _isStarting;
        private bool _disposed;

        private SessionSettingsFromLobby CurrentSettings =>
            _service.CurrentLobbyState.LobbyData.ContainsKey("settings")
                ? _service.CurrentLobbyState.Settings.Value
                : SessionSettingsMapper.FromDefaultToLobby(_defaults);

        private void OnSettingsChanged(SessionSettingsFromLobby settings) => Refresh();
        private void OnHostChanged(string host) => RefreshPermissions();
        private void OnStatusChanged(LobbyStatus status) => RefreshPermissions();
        private void OnLobbyChanged(LobbyId id) => Refresh();
        private void OnLocaleChanged(string locale) => Refresh();

        private void RefreshPermissions()
        {
            LobbyState lobby = _service.CurrentLobbyState;
            CanEdit.Value = _disposed == false && IsSaving == false && _isStarting == false &&
                string.IsNullOrEmpty(lobby.Id.Value.Value) == false &&
                lobby.HostId.Value == _auth.CurrentProfile.UserId.Value &&
                lobby.Status.Value == LobbyStatus.WaitingForPlayers;
        }

        public async UniTask SetValueAsync(LobbySetting type, int index)
        {
            if (CanEdit.Value == false) return;
            LobbySettingOption option = Settings.Value.FirstOrDefault(x => x.Type == type);
            if (option == null || index < 0 || index >= option.Choices.Count) return;
            if (index == option.SelectedIndex) return;

            LobbyState lobby = _service.CurrentLobbyState;
            LobbyId lobbyId = lobby.Id.Value;
            IsSaving = true;
            RefreshPermissions();

            try
            {
                if (_disposed || lobby.Id.Value.Value != lobbyId.Value ||
                    lobby.HostId.Value != _auth.CurrentProfile.UserId.Value ||
                    lobby.Status.Value != LobbyStatus.WaitingForPlayers) return;

                SessionSettingsFromLobby settings = CurrentSettings;
                switch (type)
                {
                    case LobbySetting.GameMode:
                        settings.GameMode = (GameModeType)index;
                        break;
                    case LobbySetting.MaxScore:
                        settings.MaxScore = _defaults.MaxScoreToReach.Values[index];
                        break;
                    case LobbySetting.SelfDamagePercent:
                        settings.SelfDamagePercent = _defaults.SelfDamagePercent.Values[index];
                        break;
                    case LobbySetting.ForwardMovementSpeed:
                        settings.Stats.ForwardMovementSpeed = _defaults.Stats.ForwardMovementSpeed.Values[index];
                        break;
                    case LobbySetting.BackwardsMovementSpeed:
                        settings.Stats.BackwardsMovementSpeed = _defaults.Stats.BackwardsMovementSpeed.Values[index];
                        break;
                    case LobbySetting.CameraMode:
                        settings.Stats.CameraMode = (CameraMode)index;
                        break;
                    case LobbySetting.MapSize:
                        settings.MapGeneration.Size = (MapSize)index;
                        break;
                    case LobbySetting.MapThickness:
                        settings.MapGeneration.Thickness = (MapThickness)index;
                        break;
                    case LobbySetting.ItemSpawnRate:
                        settings.ItemSpawn.Rate = (ItemSpawnRate)index;
                        break;
                    case LobbySetting.DangerZoneDelay:
                        settings.DangerZone.StartDelaySeconds = _defaults.DangerZone.StartDelaySeconds.Values[index];
                        break;
                    case LobbySetting.DangerZoneDuration:
                        settings.DangerZone.DurationSeconds = _defaults.DangerZone.DurationSeconds.Values[index];
                        break;
                    case LobbySetting.DangerZoneDamage:
                        settings.DangerZone.DamagePerSecond = _defaults.DangerZone.DamagePerSecond.Values[index];
                        break;
                    case LobbySetting.MinimapProjectiles:
                    case LobbySetting.MinimapItems:
                    case LobbySetting.MinimapEnemies:
                        settings.Minimap = SetMinimapValue(settings.Minimap, type, index);
                        break;
                }

                ResultType<LobbyState> result = await _service.UpdateLobbyAsync(new LobbyUpdateRequest
                {
                    Settings = settings
                });

                if (_disposed || lobby.Id.Value.Value != lobbyId.Value) return;
                if (result.IsSuccess == false) _dialog.ShowErrorFromCode("error.lobby", result.ErrorCode);
            }
            catch (Exception)
            {
                if (_disposed == false && lobby.Id.Value.Value == lobbyId.Value)
                {
                    _dialog.ShowErrorFromCode("error.lobby", "failed-to-update");
                }
            }
            finally
            {
                IsSaving = false;
                if (_disposed == false) Refresh();
            }
        }

        internal void SetStarting(bool starting)
        {
            _isStarting = starting;
            RefreshPermissions();
        }

        public void Dispose()
        {
            if (_disposed) return;

            _disposed = true;
            CanEdit.Value = false;

            _service.CurrentLobbyState.Settings.Unbind(OnSettingsChanged);
            _service.CurrentLobbyState.HostId.Unbind(OnHostChanged);
            _service.CurrentLobbyState.Status.Unbind(OnStatusChanged);
            _service.CurrentLobbyState.Id.Unbind(OnLobbyChanged);
            _localization.LocaleChanged -= OnLocaleChanged;
        }
    }
}
