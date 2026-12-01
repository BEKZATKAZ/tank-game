using NaughtyAttributes;
using System;
using System.Collections.Generic;
using Tanks.Shared.Stats;
using Tanks.Shared.Weapons.Data;
using UnityEngine;

namespace Tanks.Shared.Items.Data
{
    [Serializable]
    public sealed class PlayerStat
    {
        public float Duration = -1;
        public float Value;
        public StatValueType ValueType;
    }

    public enum ItemStatType
    {
        Flat,
        Percent,
        Seconds
    }

    [Serializable]
    public struct ItemStat
    {
        public float Value;
        public ItemStatType Type;

        public readonly StatValueType ValueType => Type is ItemStatType.Percent
            ? StatValueType.Percent
            : StatValueType.Flat;
    }

    [Serializable]
    public struct ActiveItemConfig
    {
        public float CooldownSeconds;
    }

    public interface IItemConfig
    {
        ItemIdentifier Identifier { get; }
        ItemTier Tier { get; }

        IReadOnlyDictionary<StatType, PlayerStat> PlayerStats { get; }
        IReadOnlyDictionary<string, ItemStat> ItemStats { get; }

        ItemCategory Category { get; }
        IWeaponConfig WeaponConfig { get; }
        ActiveItemConfig ActiveConfig { get; }

        ItemStat GetStat(string name);
    }

    [Serializable]
    public class ItemConfig : IItemConfig
    {
        [ReadOnly, SerializeField] private string _identifier;
        [ReadOnly, SerializeField] private ItemTier _tier;
        [ReadOnly, SerializeField] private Dictionary<StatType, PlayerStat> _playerStats;
        [ReadOnly, SerializeField] private Dictionary<string, ItemStat> _itemStats;

        [ReadOnly, SerializeField] private ItemCategory _category;
        [ReadOnly, SerializeField] private WeaponConfig _weaponConfig;
        [ReadOnly, SerializeField] private ActiveItemConfig _activeConfig;

        public ItemIdentifier Identifier => new ItemIdentifier(_identifier);
        public ItemTier Tier => _tier;

        public IReadOnlyDictionary<StatType, PlayerStat> PlayerStats => _playerStats;
        public IReadOnlyDictionary<string, ItemStat> ItemStats => _itemStats;

        public ItemCategory Category => _category;
        public IWeaponConfig WeaponConfig => _weaponConfig;
        public ActiveItemConfig ActiveConfig => _activeConfig;

        public ItemStat GetStat(string name)
        {
            if (_itemStats.TryGetValue(name, out ItemStat stat)) return stat;
            throw new KeyNotFoundException($"Stat '{name}' was not found");
        }

#if UNITY_EDITOR
        public void InitializeFromEditor(
            string id, ItemTier tier,
            Dictionary<StatType, PlayerStat> playerStats, Dictionary<string, ItemStat> stats)
        {
            _identifier = id;
            _tier = tier;
            _playerStats = playerStats;
            _itemStats = stats;
        }

        public void InitializeCategoryFromEditor(
            ItemCategory category, WeaponConfig weaponConfig, ActiveItemConfig activeConfig)
        {
            _category = category;
            _weaponConfig = weaponConfig;
            _activeConfig = activeConfig;
        }
#endif
    }
}
