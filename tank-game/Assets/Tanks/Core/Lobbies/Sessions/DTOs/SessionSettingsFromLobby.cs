using System;
using System.ComponentModel;
using Newtonsoft.Json;

namespace Tanks.Core.Lobbies.Sessions.DTOs
{
    [Serializable]
    public struct SessionSettingsFromLobby
    {
        public int PlayerCount;
        public int MaxScore;
        public int SelfDamagePercent;

        [DefaultValue(GameModeType.Deathmatch)]
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Populate)]
        public GameModeType GameMode;

        public PlayerStatSettingsFromLobby Stats;
        public MapGenerationSettingsFromLobby MapGeneration;
        public ItemSpawnSettingsFromLobby ItemSpawn;
        public DangerZoneSettingsFromLobby DangerZone;

        [JsonProperty]
        public MinimapSettingsFromLobby? Minimap { get; set; }
    }
}
