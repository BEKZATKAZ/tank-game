using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using Tanks.Core;
using Tanks.Core.Lobbies;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Core.Lobbies.UseCases;
using Tanks.Localization;
using Tanks.UI.Menus.Dialogs;
using Tanks.UI.Menus.Loading;
using Tanks.UI.Menus.Sections;
using Tanks.Utils;

namespace Tanks.UI.Menus.LobbyRoom
{
    public sealed partial class LobbyRoomViewModel : IViewModel, IDisposable
    {
        public LobbyRoomViewModel(
            ILobbyService service,
            IAuthService auth,
            IDialogScreenService dialog,
            IMenuSectionService navigation,
            ILoadingScreenService loading,
            ILocalizationDatabase localization,
            IPrepareServerUseCase startServer,
            IConnectToServerUseCase connectToServer,
            LobbySettingsViewModel settings)
        {
            _service = service;
            _auth = auth;
            _dialog = dialog;
            _navigation = navigation;
            _loading = loading;
            _localization = localization;
            _startServer = startServer;
            _connectToServer = connectToServer;

            Settings = settings;
            Teams = new LobbyTeamsViewModel(service, dialog, localization);
            Settings.CanEdit.Bind(OnCanEditChanged);
            Settings.Settings.Bind(OnSettingsChanged);
            Teams.IsUpdating.Bind(OnCanEditChanged);

            _service.CurrentLobbyState.Players.Bind(OnPlayersChanged);
            _service.CurrentLobbyState.Id.Bind(OnLobbyChanged);

            _service.LobbyDeleted += OnLobbyDeleted;
            _localization.LocaleChanged += OnLocaleChanged;

            _service.CurrentLobbyState.Status.Bind(OnStatusChanged);
            _service.CurrentLobbyState.ServerConfirmedSettings.Bind(OnConnectionAllowed);
            RefreshReadiness();
        }

        public LobbySettingsViewModel Settings { get; }
        public LobbyTeamsViewModel Teams { get; }
        public BindableProperty<bool> CanStart { get; } = new();
        public BindableProperty<bool> CanReady { get; } = new();
        public BindableProperty<string> ReadyText { get; } = new();
        public BindableProperty<string> Status { get; } = new();

        public IReadOnlyBindableProperty<string> Name => _service.CurrentLobbyState.Name;
        public IReadOnlyBindableProperty<LobbyAddress> Address => _service.CurrentLobbyState.Address;

        private readonly ILobbyService _service;
        private readonly IAuthService _auth;
        private readonly IDialogScreenService _dialog;
        private readonly IMenuSectionService _navigation;
        private readonly ILoadingScreenService _loading;
        private readonly ILocalizationDatabase _localization;
        private readonly IPrepareServerUseCase _startServer;
        private readonly IConnectToServerUseCase _connectToServer;

        private bool _isStarting;
        private bool _isUpdatingReady;
        private bool _startAttempted;
        private bool _disposed;

        private void OnStatusChanged(LobbyStatus status)
        {
            RefreshReadiness();
            string entry = status switch
            {
                LobbyStatus.PreparingServer => "preparing-server",
                LobbyStatus.Connecting => "connecting",
                _ => null
            };

            if (entry is null)
            {
                Status.Value = "";
                return;
            }

            _localization.TryGet("Menus", $"menu.lobby.{entry}", out var statusText);
            Status.Value = statusText?.Get() ?? "";
        }

        private void OnCanEditChanged(bool canEdit)
        {
            RefreshReadiness();
        }

        private void OnSettingsChanged(IReadOnlyList<LobbySettingOption> settings)
        {
            RefreshReadiness();
        }

        private void OnPlayersChanged(IDictionary<string, LobbyPlayerState> players)
        {
            RefreshReadiness();
        }

        private void OnLocaleChanged(string locale)
        {
            Teams.RefreshLocale();
            RefreshReadiness();
        }

        private void OnLobbyChanged(LobbyId id)
        {
            _startAttempted = false;
            RefreshReadiness();
        }

        private void OnLobbyDeleted(string hostId)
        {
            if (_auth.CurrentProfile.UserId.Value == hostId) return;
            _dialog.ShowErrorFromCode("error.lobby", "lobby-disbanded");
            _navigation.OpenSection(MenuSectionType.Main);
        }

        private void RefreshReadiness()
        {
            LobbyState lobby = _service.CurrentLobbyState;
            if (lobby.IsApplyingSnapshot) return;

            string userId = _auth.CurrentProfile.UserId.Value;
            bool member = lobby.Players.Value.TryGetValue(userId ?? "", out LobbyPlayerState player);
            bool waiting = _disposed == false && _isStarting == false &&
                string.IsNullOrEmpty(lobby.Id.Value.Value) == false &&
                lobby.Status.Value == LobbyStatus.WaitingForPlayers;

            bool teams = Settings.GameMode == GameModeType.Teams;
            int team = player.TeamNumber;
            bool hasRequiredTeam = teams == false || team != 0;
            bool eligible = lobby.AllPlayersReady &&
                (teams == false || LobbyTeams.CanStart(lobby.Players.Value.Values));

            bool showTeams = teams && member && string.IsNullOrEmpty(lobby.Id.Value.Value) == false;
            Teams.Refresh(showTeams, waiting && _isUpdatingReady == false, team);

            CanReady.Value = waiting && member && _isUpdatingReady == false && hasRequiredTeam &&
                Teams.IsUpdating.Value == false;

            string entry = hasRequiredTeam && lobby.IsPlayerReady(player) ? "unready" : "ready";

            _localization.TryGet("Menus", $"menu.lobby.{entry}", out var text);
            ReadyText.Value = text?.Get() ?? entry.ToUpperInvariant();
            CanStart.Value = waiting && Settings.CanEdit.Value && member &&
                lobby.HostId.Value == userId && eligible &&
                _isUpdatingReady == false && Teams.IsUpdating.Value == false;

            if (eligible == false) _startAttempted = false;
            if (CanStart.Value && _startAttempted == false) StartGameAsync().Forget();
        }

        public async UniTask ToggleReadyAsync()
        {
            if (CanReady.Value == false) return;
            LobbyState lobby = _service.CurrentLobbyState;
            LobbyId id = lobby.Id.Value;
            bool ready = lobby.IsPlayerReady(lobby.Players.Value[_auth.CurrentProfile.UserId.Value]);
            _isUpdatingReady = true;
            RefreshReadiness();

            try
            {
                ResultType result = await _service.SetReadyAsync(ready == false);

                if (_disposed || lobby.Id.Value.Value != id.Value) return;

                if (result.IsSuccess == false)
                {
                    _dialog.ShowErrorFromCode("error.lobby", result.ErrorCode);
                }
            }
            catch (Exception)
            {
                if (_disposed == false && lobby.Id.Value.Value == id.Value)
                {
                    _dialog.ShowErrorFromCode("error.lobby", "failed-to-update");
                }
            }
            finally
            {
                _isUpdatingReady = false;
                if (_disposed == false) RefreshReadiness();
            }
        }

        public void Dispose()
        {
            _disposed = true;
            CanStart.Value = false;
            CanReady.Value = false;

            Settings.CanEdit.Unbind(OnCanEditChanged);
            Settings.Settings.Unbind(OnSettingsChanged);
            Teams.IsUpdating.Unbind(OnCanEditChanged);
            _service.CurrentLobbyState.Players.Unbind(OnPlayersChanged);
            _service.CurrentLobbyState.Id.Unbind(OnLobbyChanged);

            _service.LobbyDeleted -= OnLobbyDeleted;
            _localization.LocaleChanged -= OnLocaleChanged;

            _service.CurrentLobbyState.Status.Unbind(OnStatusChanged);
            _service.CurrentLobbyState.ServerConfirmedSettings.Unbind(OnConnectionAllowed);

            Settings.Dispose();
            Teams.Dispose();
        }
    }
}
