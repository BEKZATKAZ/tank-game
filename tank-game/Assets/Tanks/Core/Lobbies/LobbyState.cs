using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Core.Lobbies.Sessions.DTOs;
using Tanks.Utils;
using Tanks.Core.Players;

namespace Tanks.Core.Lobbies
{
    public struct LobbyPlayerState
    {
        public readonly string DisplayName
        {
            get => Data != null && Data.TryGetValue("username", out string username) ? username : UserId;
        }

        public readonly bool IsReady => Data != null &&
            Data.TryGetValue("ready", out string ready) && bool.TryParse(ready, out bool value) && value;

        public readonly int TeamNumber => Data != null &&
            Data.TryGetValue("team", out string team) &&
            int.TryParse(team, NumberStyles.Integer, CultureInfo.InvariantCulture, out int number)
                ? LobbyTeams.Normalize(number) : 0;

        public readonly string ReadyRevision => Data != null &&
            Data.TryGetValue("ready-revision", out string revision) ? revision : "";

        public readonly PlayerDisplayData DisplayData
        {
            get
            {
                int level = 0;
                string body = "v3-body";
                string turret = "v3-turret";

                if (Data != null)
                {
                    if (Data.TryGetValue("level", out string value)) int.TryParse(value, out level);
                    if (Data.TryGetValue("body", out string bodyId)) body = bodyId;
                    if (Data.TryGetValue("turret", out string turretId)) turret = turretId;
                }

                return new PlayerDisplayData
                {
                    DisplayName = DisplayName,
                    Level = Math.Max(0, level),
                    Equipped = new EquippedCosmetics { Body = body, Turret = turret }
                };
            }
        }

        public string UserId;
        public IDictionary<string, string> Data;
    }

    public enum LobbyStatus
    {
        WaitingForPlayers,
        PreparingServer,
        Connecting
    };

    public sealed class LobbyState
    {
        public LobbyState()
        {
            Players = new(new Dictionary<string, LobbyPlayerState>());
            LobbyData = new Dictionary<string, string>();
        }

        public BindableProperty<LobbyId> Id { get; } = new();
        public BindableProperty<LobbyAddress> Address { get; } = new();

        public BindableProperty<string> HostId { get; } = new();
        public BindableProperty<string> Name { get; } = new();
        public BindableProperty<int> MaxPlayerCount { get; } = new();

        public BindableProperty<IDictionary<string, LobbyPlayerState>> Players { get; }
        public IDictionary<string, string> LobbyData { get; }

        public BindableProperty<string> JoinCode { get; } = new();
        public BindableProperty<LobbyStatus> Status { get; } = new();
        public BindableProperty<SessionSettingsFromLobby> Settings { get; } = new();
        public BindableProperty<SessionSettings> ServerConfirmedSettings { get; } = new();
        public bool IsApplyingSnapshot { get; set; }

        public string ReadyRevision => LobbyData.TryGetValue("ready-revision", out string revision)
            ? revision : "";

        public GameModeType GetGameMode(ISessionDefaultSettingsConfig defaults)
        {
            GameModeType fallback = defaults?.GameMode.Default ?? GameModeType.Deathmatch;
            if (LobbyData.ContainsKey("settings") == false) return fallback;

            GameModeType mode = Settings.Value.GameMode;
            return Enum.IsDefined(typeof(GameModeType), mode) ? mode : fallback;
        }

        public bool IsPlayerReady(LobbyPlayerState player) =>
            player.IsReady && player.ReadyRevision == ReadyRevision;

        public bool AllPlayersReady
        {
            get
            {
                if (Players.Value is not { Count: > 0 }) return false;
                foreach (LobbyPlayerState player in Players.Value.Values)
                {
                    if (IsPlayerReady(player) == false) return false;
                }

                return true;
            }
        }

        public void Refresh()
        {
            LobbyData.TryGetValue("join-code", out string code);
            LobbyData.TryGetValue("status", out string statusString);
            LobbyData.TryGetValue("settings", out string settingsJson);
            LobbyData.TryGetValue("server-confirmed-settings", out string serverSettingsJson);

            int.TryParse(statusString, out int status);

            JoinCode.Value = code;
            Status.Value = (LobbyStatus)status;

            TryDeserializeFromJson(Settings, settingsJson);
            TryDeserializeFromJson(ServerConfirmedSettings, serverSettingsJson);
        }

        public void Reset()
        {
            Id.Value = default;
            Address.Value = default;
            LobbyData.Clear();
            Settings.Value = default;
            ServerConfirmedSettings.Value = default;
            Status.Value = default;
            HostId.Value = default;
            MaxPlayerCount.Value = default;
            Players.Value = new Dictionary<string, LobbyPlayerState>();
        }

        private void TryDeserializeFromJson<T>(BindableProperty<T> destination, string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;

            try
            {
                destination.Value = JsonConvert.DeserializeObject<T>(json);
            }
            catch
            {

            }
        }
    }
}
