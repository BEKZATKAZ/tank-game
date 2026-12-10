namespace Tanks.Core.Lobbies.Sessions
{
    public interface ISessionDefaultSettingsConfig
    {
        PossibleIntegers DesiredPlayerCount { get; }
        PossibleIntegers MaxScoreToReach { get; }
        PossibleIntegers SelfDamagePercent { get; }
        PossibleEnum<GameModeType> GameMode { get; }

        DefaultPlayerStats Stats { get; }
        DefaultMapGeneration MapGeneration { get; }
        DefaultItemSpawn ItemSpawn { get; }
        DefaultDangerZone DangerZone { get; }
        DefaultMinimap Minimap { get; }
    }
}
