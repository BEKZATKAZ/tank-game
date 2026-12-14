using System;
using UnityEngine;

namespace Tanks.Core.Lobbies.Sessions
{
    public interface ISessionSettings
    {
        int DesiredPlayerCount { get; }
        int MaxScore { get; }
        int SelfDamagePercent { get; }
        GameModeType GameMode { get; }

        PlayerStatSettings Stats { get; }
        MapGenerationSettings MapGeneration { get; }
        ItemSpawnSettings ItemSpawn { get; }
        DangerZoneSettings DangerZone { get; }
        MinimapSettings Minimap { get; }
    }

    public enum GameModeType
    {
        Teams,
        Deathmatch
    }

    public enum CameraMode
    {
        Classic,
        Wide
    }

    public enum MinimapProjectileVisibility
    {
        None,
        Allies,
        All
    }

    public enum MinimapItemVisibility
    {
        None,
        All
    }

    public enum MinimapEnemyVisibility
    {
        None,
        WhenMakingNoise,
        All
    }

    [Serializable]
    public struct PlayerStatSettings
    {
        public int ForwardMovementSpeed;
        public int BackwardsMovementSpeed;
        public CameraMode CameraMode;
    }

    [Serializable]
    public struct MapGenerationSettings
    {
        public Vector2Int Resolution;
        public int WallWidth;
    }

    [Serializable]
    public struct ItemSpawnSettings
    {
        public int MinCooldownSeconds;
        public int MaxCooldownSeconds;
        public int MinDistanceToPlayers;
    }

    [Serializable]
    public struct DangerZoneSettings
    {
        public int StartDelaySeconds;
        public int DurationSeconds;
        public uint DamagePerSecond;
    }

    [Serializable]
    public struct MinimapSettings
    {
        public MinimapProjectileVisibility ProjectileVisibility;
        public MinimapItemVisibility ItemVisibility;
        public MinimapEnemyVisibility EnemyVisibility;
    }

    [Serializable]
    public struct SessionSettings : ISessionSettings
    {
        public int DesiredPlayerCount { get; set; }
        public int MaxScore { get; set; }
        public int SelfDamagePercent { get; set; }
        public GameModeType GameMode { get; set; }

        public PlayerStatSettings Stats { get; set; }
        public MapGenerationSettings MapGeneration { get; set; }
        public ItemSpawnSettings ItemSpawn { get; set; }
        public DangerZoneSettings DangerZone { get; set; }
        public MinimapSettings Minimap { get; set; }
    }
}
