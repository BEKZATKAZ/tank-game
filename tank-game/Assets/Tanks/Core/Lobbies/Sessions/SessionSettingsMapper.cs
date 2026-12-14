using Tanks.Core.Lobbies.Sessions.DTOs;

namespace Tanks.Core.Lobbies.Sessions
{
    public static class SessionSettingsMapper
    {
        public static SessionSettings FromLobby(
            SessionSettingsFromLobby from,
            ISessionDefaultSettingsConfig defaultConfig)
        {
            DefaultPlayerStats stats = defaultConfig.Stats;
            DefaultMapGeneration mapGeneration = defaultConfig.MapGeneration;
            DefaultItemSpawn itemSpawn = defaultConfig.ItemSpawn;
            DefaultDangerZone dangerZone = defaultConfig.DangerZone;

            int itemMaxCooldown = defaultConfig.ItemSpawn.CooldownSeconds
                .GetValueFromValue(from.ItemSpawn.Rate);

            return new SessionSettings
            {
                DesiredPlayerCount = defaultConfig.DesiredPlayerCount
                    .CorrectValue(from.PlayerCount),

                MaxScore = defaultConfig.MaxScoreToReach
                    .CorrectValue(from.MaxScore),

                SelfDamagePercent = defaultConfig.SelfDamagePercent
                    .CorrectValue(from.SelfDamagePercent),

                GameMode = defaultConfig.GameMode
                    .CorrectValue(from.GameMode),

                Stats = new PlayerStatSettings
                {
                    ForwardMovementSpeed = stats.ForwardMovementSpeed
                        .CorrectValue(from.Stats.ForwardMovementSpeed),

                    BackwardsMovementSpeed = stats.BackwardsMovementSpeed
                        .CorrectValue(from.Stats.BackwardsMovementSpeed),

                    CameraMode = stats.CameraMode.CorrectValue(from.Stats.CameraMode)
                },

                MapGeneration = new MapGenerationSettings
                {
                    Resolution = mapGeneration.Resolution
                        .GetValueFromEnum(from.MapGeneration.Size),

                    WallWidth = mapGeneration.WallWidth
                        .GetValueFromValue(from.MapGeneration.Thickness)
                },

                ItemSpawn = new ItemSpawnSettings
                {
                    MinCooldownSeconds = (int)(itemMaxCooldown * 0.5f),
                    MaxCooldownSeconds = itemMaxCooldown,
                    MinDistanceToPlayers = itemSpawn.MinDistanceToPlayers
                },

                DangerZone = new DangerZoneSettings
                {
                    StartDelaySeconds = dangerZone.StartDelaySeconds
                        .CorrectValue(from.DangerZone.StartDelaySeconds),

                    DurationSeconds = dangerZone.DurationSeconds
                        .CorrectValue(from.DangerZone.DurationSeconds),

                    DamagePerSecond = (uint)dangerZone.DamagePerSecond
                        .CorrectValue(from.DangerZone.DamagePerSecond)
                },

                Minimap = ResolveMinimap(from.Minimap, defaultConfig)
            };
        }

        public static SessionSettingsFromLobby FromDefaultToLobby(
            ISessionDefaultSettingsConfig defaultConfig)
        {
            DefaultPlayerStats stats = defaultConfig.Stats;
            DefaultMapGeneration mapGeneration = defaultConfig.MapGeneration;
            DefaultItemSpawn itemSpawn = defaultConfig.ItemSpawn;
            DefaultDangerZone dangerZone = defaultConfig.DangerZone;

            return new SessionSettingsFromLobby
            {
                PlayerCount = defaultConfig.DesiredPlayerCount.Default,
                MaxScore = defaultConfig.MaxScoreToReach.Default,
                SelfDamagePercent = defaultConfig.SelfDamagePercent.Default,
                GameMode = defaultConfig.GameMode.Default,

                Stats = new PlayerStatSettingsFromLobby
                {
                    ForwardMovementSpeed = stats.ForwardMovementSpeed.Default,
                    BackwardsMovementSpeed = stats.BackwardsMovementSpeed.Default,
                    CameraMode = stats.CameraMode.Default
                },

                MapGeneration = new MapGenerationSettingsFromLobby
                {
                    Size = mapGeneration.Resolution.GetDefaultAs<MapSize>(),
                    Thickness = mapGeneration.WallWidth.GetDefaultAs<MapThickness>()
                },

                ItemSpawn = new ItemSpawnSettingsFromLobby
                {
                    Rate = itemSpawn.CooldownSeconds.GetDefaultAs<ItemSpawnRate>()
                },

                DangerZone = new DangerZoneSettingsFromLobby
                {
                    StartDelaySeconds = dangerZone.StartDelaySeconds.Default,
                    DurationSeconds = dangerZone.DurationSeconds.Default,
                    DamagePerSecond = dangerZone.DamagePerSecond.Default
                },

                Minimap = NormalizeLobbyMinimap(null, defaultConfig)
            };
        }
        public static MinimapSettings ResolveMinimap(
            MinimapSettingsFromLobby? settings,
            ISessionDefaultSettingsConfig defaults)
        {
            MinimapSettingsFromLobby normalized =
                NormalizeLobbyMinimap(settings, defaults);

            return new MinimapSettings
            {
                ProjectileVisibility = normalized.ProjectileVisibility,
                ItemVisibility = normalized.ItemVisibility,
                EnemyVisibility = normalized.EnemyVisibility
            };
        }

        public static MinimapSettingsFromLobby NormalizeLobbyMinimap(
            MinimapSettingsFromLobby? settings,
            ISessionDefaultSettingsConfig defaults)
        {
            DefaultMinimap config = defaults?.Minimap ?? new DefaultMinimap();
            PossibleEnum<MinimapProjectileVisibility> projectiles =
                config.ProjectileVisibility;

            return new MinimapSettingsFromLobby
            {
                ProjectileVisibility = projectiles.CorrectValue(
                    settings?.ProjectileVisibility ?? projectiles.Default),
                ItemVisibility = config.ItemVisibility.CorrectValue(
                    settings?.ItemVisibility ?? config.ItemVisibility.Default),
                EnemyVisibility = config.EnemyVisibility.CorrectValue(
                    settings?.EnemyVisibility ?? config.EnemyVisibility.Default)
            };
        }
    }
}
