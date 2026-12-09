using Cysharp.Threading.Tasks;
using System;
using Tanks.Core;
using Tanks.Core.Lobbies;
using Tanks.Core.Lobbies.Payloads;
using Tanks.Core.Lobbies.Sessions;
using Tanks.UI.Menus.Sections;

namespace Tanks.UI.Menus.LobbyRoom
{
    public sealed partial class LobbyRoomViewModel
    {
        private void OnConnectionAllowed(SessionSettings settings)
        {
            // Join code is updated before settings
            string code = _service.CurrentLobbyState.JoinCode.Value;

            // Prevent false updates when we switch to another lobby
            if (string.IsNullOrWhiteSpace(code)) return;

            _connectToServer.Load(code, settings);
        }

        public async UniTask StartGameAsync()
        {
            if (CanStart.Value == false || _isStarting || _startAttempted ||
                _service.CurrentLobbyState.HostId.Value != _auth.CurrentProfile.UserId.Value ||
                _service.CurrentLobbyState.AllPlayersReady == false) return;

            _startAttempted = true;
            _isStarting = true;
            Settings.SetStarting(true);
            LobbyId lobbyId = _service.CurrentLobbyState.Id.Value;

            try
            {
                ResultType<string> result = await _startServer.PrepareAsync();
                
                if (_disposed || _service.CurrentLobbyState.Id.Value.Value != lobbyId.Value) return;
                if (result.IsSuccess) return;

                _dialog.ShowErrorFromCode("error.lobby", result.ErrorCode);
                
                await RestoreWaitingAsync(lobbyId);
            }
            catch (Exception)
            {
                if (_disposed == false && _service.CurrentLobbyState.Id.Value.Value == lobbyId.Value)
                {
                    _dialog.ShowErrorFromCode("error.lobby", "failed-to-update");
                    await RestoreWaitingAsync(lobbyId);
                }
            }
            finally
            {
                _isStarting = false;
                Settings.SetStarting(false);
            }
        }

        private async UniTask RestoreWaitingAsync(LobbyId lobbyId)
        {
            if (_service.CurrentLobbyState.Id.Value.Value != lobbyId.Value ||
                _service.CurrentLobbyState.HostId.Value != _auth.CurrentProfile.UserId.Value) return;

            try
            {
                ResultType restored = await _service.UpdateLobbyAsync(new LobbyUpdateRequest
                {
                    Status = LobbyStatus.WaitingForPlayers,
                    IsLocked = false
                });

                if (_disposed || _service.CurrentLobbyState.Id.Value.Value != lobbyId.Value) return;
                if (restored.IsSuccess == false) _dialog.ShowErrorFromCode("error.lobby", restored.ErrorCode);
            }
            catch (Exception)
            {
                if (_disposed == false && _service.CurrentLobbyState.Id.Value.Value == lobbyId.Value)
                {
                    _dialog.ShowErrorFromCode("error.lobby", "failed-to-update");
                }
            }
        }

        public void LeaveLobbyConfirmation()
        {
            _dialog.ShowConfirmation("leave-lobby", onYes: async () =>
            {
                _localization.TryGet("Menus", "menu.lobby.leaving", out var leaving);
                _loading.Begin(leaving);
                _navigation.OpenSection(MenuSectionType.None, instant: true);

                ResultType result = await _service.LeaveLobbyAsync();
                _loading.End();

                if (result.IsSuccess)
                {
                    _navigation.OpenSection(MenuSectionType.Main);
                    return;
                }

                _dialog.ShowErrorFromCode("error.lobby", result.ErrorCode);
                _navigation.OpenSection(MenuSectionType.LobbyRoom, instant: true);
            });
        }
    }
}
