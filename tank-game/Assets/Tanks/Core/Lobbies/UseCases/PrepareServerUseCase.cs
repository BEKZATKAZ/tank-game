using Cysharp.Threading.Tasks;
using System.Collections.Generic;
using System.Threading;
using Tanks.Core.Common.Processes;
using Tanks.Core.Lobbies.Payloads;
using Tanks.Core.Lobbies.Responses;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Core.Lobbies.Sessions.DTOs;

namespace Tanks.Core.Lobbies.UseCases
{
    public interface IPrepareServerUseCase
    {
        UniTask<ResultType<string>> PrepareAsync();
    }

    public sealed class PrepareServerUseCase : IPrepareServerUseCase
    {
        public PrepareServerUseCase(
            IClientCommunicationService client,
            ILobbyService lobbyService,
            IAuthService auth,
            ISessionSettingsService settings)
        {
            _client = client;
            _lobbyService = lobbyService;
            _auth = auth;
            _settings = settings;
        }

        private readonly IClientCommunicationService _client;
        private readonly ILobbyService _lobbyService;
        private readonly IAuthService _auth;
        private readonly ISessionSettingsService _settings;

        public async UniTask<ResultType<string>> PrepareAsync()
        {
            LobbyState lobby = _lobbyService.CurrentLobbyState;
            LobbyId lobbyId = lobby.Id.Value;

            if (string.IsNullOrEmpty(lobbyId.Value) ||
                lobby.HostId.Value != _auth.CurrentProfile.UserId.Value ||
                lobby.Status.Value != LobbyStatus.WaitingForPlayers || CanStart(lobby) == false)
            {
                return Result.Failure<string>("failed-to-update");
            }

            lobby.Status.Value = LobbyStatus.PreparingServer;

            ResultType starting = await _lobbyService.UpdateLobbyAsync(new LobbyUpdateRequest
            {
                Status = LobbyStatus.PreparingServer,
                IsLocked = true
            });

            if (starting.IsSuccess == false)
            {
                return Result.Failure<string>(starting.ErrorCode);
            }

            if (lobby.Id.Value.Value != lobbyId.Value ||
                lobby.HostId.Value != _auth.CurrentProfile.UserId.Value || CanStart(lobby) == false)
            {
                return Result.Failure<string>("failed-to-update");
            }

            SessionSettingsFromLobby settings = lobby.LobbyData.ContainsKey("settings")
                ? lobby.Settings.Value
                : SessionSettingsMapper.FromDefaultToLobby(_settings.DefaultSettings);

            settings.PlayerCount = lobby.Players.Value.Count;
            Dictionary<string, int> teams = null;

            if (lobby.GetGameMode(_settings.DefaultSettings) == GameModeType.Teams)
            {
                teams = new Dictionary<string, int>(settings.PlayerCount);

                foreach (KeyValuePair<string, LobbyPlayerState> player in lobby.Players.Value)
                {
                    teams.Add(player.Key, player.Value.TeamNumber);
                }
            }

            using CancellationTokenSource timeout = new CancellationTokenSource(15000);

            ResultType<ServerStandBy> standBy = await _client
                .SendRequestAsync<PrepareServerRequest, ServerStandBy>(new PrepareServerRequest
                {
                    Settings = settings,
                    TeamsByPlayerId = teams
                }, timeout.Token);

            if (standBy.IsSuccess == false) return Result.Failure<string>(standBy.ErrorCode);
            if (lobby.Id.Value.Value != lobbyId.Value ||
                lobby.HostId.Value != _auth.CurrentProfile.UserId.Value)
            {
                return Result.Failure<string>("failed-to-update");
            }

            string joinCode = standBy.Value.JoinCode;

            ResultType started = await _lobbyService.UpdateLobbyAsync(new LobbyUpdateRequest
            {
                JoinCode = joinCode,
                Status = LobbyStatus.Connecting,
                ServerConfirmedSettings = standBy.Value.Settings
            });

            if (started.IsSuccess)
            {
                _settings.SetSettings(standBy.Value.Settings);
                return joinCode;
            }

            return Result.Failure<string>(started.ErrorCode);
        }

        private bool CanStart(LobbyState lobby) => lobby.AllPlayersReady &&
            (lobby.GetGameMode(_settings.DefaultSettings) != GameModeType.Teams ||
                LobbyTeams.CanStart(lobby.Players.Value.Values));
    }
}
