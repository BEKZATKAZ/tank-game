using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Tanks.Core;
using Tanks.Core.Lobbies;
using Tanks.Core.Lobbies.Sessions;
using Unity.Services.Lobbies;
using Unity.Services.Lobbies.Models;

using static Unity.Services.Lobbies.Models.PlayerDataObject;

namespace Tanks.Infrastructure.Lobbies
{
    public sealed partial class UGSLobbyService
    {
        public async Task<ResultType> SetReadyAsync(bool ready)
        {
            if (TryGetWaitingPlayer(out LobbyPlayerState player) == false ||
                (ready && IsTeamsMode && player.TeamNumber == 0))
            {
                return Result.Failure("failed-to-update");
            }

            Dictionary<string, PlayerDataObject> data = new()
            {
                ["ready"] = new(VisibilityOptions.Member, ready.ToString())
            };

            string revision = CurrentLobbyState.ReadyRevision;
            if (revision.Length > 0)
            {
                data["ready-revision"] = new PlayerDataObject(VisibilityOptions.Member, revision);
            }

            return await UpdatePlayerDataAsync(player.UserId, data);
        }

        public async Task<ResultType> SetTeamAsync(int team)
        {
            if (TryGetWaitingPlayer(out LobbyPlayerState player) == false || IsTeamsMode == false)
            {
                return Result.Failure("failed-to-update");
            }

            team = LobbyTeams.Normalize(team);
            if (player.TeamNumber == team) return Result.Success();

            return await UpdatePlayerDataAsync(player.UserId, new Dictionary<string, PlayerDataObject>
            {
                ["team"] = new(VisibilityOptions.Member, team.ToString(CultureInfo.InvariantCulture)),
                ["ready"] = new(VisibilityOptions.Member, bool.FalseString)
            });
        }

        private bool IsTeamsMode =>
            CurrentLobbyState.GetGameMode(_settings.DefaultSettings) == GameModeType.Teams;

        private bool TryGetWaitingPlayer(out LobbyPlayerState player)
        {
            string userId = _auth.CurrentProfile.UserId.Value;
            player = default;

            return string.IsNullOrEmpty(CurrentLobbyState.Id.Value.Value) == false &&
                CurrentLobbyState.Status.Value == LobbyStatus.WaitingForPlayers &&
                userId != null && CurrentLobbyState.Players.Value.TryGetValue(userId, out player);
        }

        private async Task<ResultType> UpdatePlayerDataAsync(
            string userId,
            Dictionary<string, PlayerDataObject> data)
        {
            string lobbyId = CurrentLobbyState.Id.Value.Value;

            return await UGSLobbyMapper.MapAsync(() => RememberCurrentLobbyAsync(
                Service.UpdatePlayerAsync(lobbyId, userId, new UpdatePlayerOptions { Data = data })),
                CurrentLobbyState, errorCode: "failed-to-update");
        }
    }
}
