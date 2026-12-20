using System;
using System.Linq;
using System.Text.RegularExpressions;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Core.Lobbies.Sessions.DTOs;

namespace Tanks.UI.Menus.LobbyRoom
{
    public sealed partial class LobbySettingsViewModel
    {
        private string Localize(string key)
        {
            return _localization.TryGet("Menus", key, out var text) ? text.Get() : key;
        }

        private LobbySettingOption Numeric(
            LobbySetting type, string key, PossibleIntegers values, int current, string suffix = "")
        {
            return new LobbySettingOption
            {
                Type = type,
                Label = Localize("menu.lobby.settings." + key),
                Choices = values.Values.Select(x => x.ToString() + suffix).ToList(),
                SelectedIndex = Array.IndexOf(values.Values, values.CorrectValue(current))
            };
        }

        private LobbySettingOption EnumOption<T>(LobbySetting type, string key, T current)
            where T : Enum
        {
            T[] values = (T[])Enum.GetValues(typeof(T));
            string prefix = "menu.lobby.settings.";

            return new LobbySettingOption
            {
                Type = type,
                Label = Localize(prefix + key),
                Choices = values.Select(x => Localize(
                    prefix + key + "." + ToKebabCase(x).ToLowerInvariant())).ToList(),
                SelectedIndex = Math.Max(Array.IndexOf(values, current), 0)
            };
        }

        private void Refresh()
        {
            var settings = CurrentSettings;
            var minimap = SessionSettingsMapper.NormalizeLobbyMinimap(settings.Minimap, _defaults);

            LobbySettingOption[] options =
            {
                EnumOption(LobbySetting.GameMode, "game-mode", GameMode),
                Numeric(LobbySetting.MaxScore, "max-score", _defaults.MaxScoreToReach, settings.MaxScore),
                Numeric(LobbySetting.SelfDamagePercent, "self-damage-percent",
                    _defaults.SelfDamagePercent, settings.SelfDamagePercent, "%"),

                Numeric(LobbySetting.ForwardMovementSpeed, "forward-movement-speed",
                    _defaults.Stats.ForwardMovementSpeed, settings.Stats.ForwardMovementSpeed),
                Numeric(LobbySetting.BackwardsMovementSpeed, "backwards-movement-speed",
                    _defaults.Stats.BackwardsMovementSpeed, settings.Stats.BackwardsMovementSpeed),
                EnumOption(LobbySetting.CameraMode, "camera", settings.Stats.CameraMode),
                
                EnumOption(LobbySetting.MapSize, "map-size", settings.MapGeneration.Size),
                EnumOption(LobbySetting.MapThickness, "wall-thickness", settings.MapGeneration.Thickness),
                EnumOption(LobbySetting.ItemSpawnRate, "item-spawn-rate", settings.ItemSpawn.Rate),
                
                Numeric(LobbySetting.DangerZoneDelay, "danger-zone-delay",
                    _defaults.DangerZone.StartDelaySeconds, settings.DangerZone.StartDelaySeconds),
                Numeric(LobbySetting.DangerZoneDuration, "danger-zone-duration",
                    _defaults.DangerZone.DurationSeconds, settings.DangerZone.DurationSeconds),
                Numeric(LobbySetting.DangerZoneDamage, "danger-zone-damage",
                    _defaults.DangerZone.DamagePerSecond, settings.DangerZone.DamagePerSecond),

                EnumOption(LobbySetting.MinimapProjectiles, "minimap-projectiles", minimap.ProjectileVisibility),
                EnumOption(LobbySetting.MinimapItems, "minimap-items", minimap.ItemVisibility),
                EnumOption(LobbySetting.MinimapEnemies, "minimap-enemies", minimap.EnemyVisibility)
            };

            foreach (LobbySettingOption option in options)
            {
                string section = option.Type switch
                {
                    LobbySetting.GameMode => "match",
                    LobbySetting.ForwardMovementSpeed => "player",
                    LobbySetting.MapSize => "arena",
                    LobbySetting.DangerZoneDelay => "danger-zone",
                    LobbySetting.MinimapProjectiles => "minimap",
                    _ => null
                };

                if (section != null)
                {
                    option.SectionHeading = Localize("menu.lobby.settings.section." + section);
                }
            }

            Settings.Value = options;
            RefreshPermissions();
        }

        private MinimapSettingsFromLobby SetMinimapValue(
            MinimapSettingsFromLobby? current, LobbySetting type, int index)
        {
            MinimapSettingsFromLobby settings =
                SessionSettingsMapper.NormalizeLobbyMinimap(current, _defaults);

            switch (type)
            {
                case LobbySetting.MinimapProjectiles:
                    settings.ProjectileVisibility = (MinimapProjectileVisibility)index;
                    break;
                case LobbySetting.MinimapItems:
                    settings.ItemVisibility = (MinimapItemVisibility)index;
                    break;
                case LobbySetting.MinimapEnemies:
                    settings.EnemyVisibility = (MinimapEnemyVisibility)index;
                    break;
            }

            return settings;
        }

        private static string ToKebabCase<T>(T value)
        {
            string str = value.ToString();
            str = Regex.Replace(str, @"([A-Z]+)([A-Z][a-z])", "$1-$2");
            str = Regex.Replace(str, @"([a-z\d])([A-Z])", "$1-$2");
            return str.ToLowerInvariant();
        }
    }
}
