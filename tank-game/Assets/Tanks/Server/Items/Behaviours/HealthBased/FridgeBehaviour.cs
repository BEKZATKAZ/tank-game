using System;
using System.Linq;
using Tanks.Server.Weapons.Projectiles;
using Tanks.Shared.Driving;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles.Modules;
using Unity.Mathematics;

namespace Tanks.Server.Items.Behaviours.HealthBased
{
    [ItemBehaviour("supplies-in-the-fridge")]
    public sealed class FridgeBehaviour : ItemBehaviourBase
    {
        private static readonly StatType[] _types =
            (StatType[])Enum.GetValues(typeof(StatType));

        private IWeaponHolderBehaviour _weaponOwner;
        private ITankDriveBehaviour _driveBehaviour;

        public override void OnPickup()
        {
            _driveBehaviour = Owner.GetBehaviour<ITankDriveBehaviour>();
            _weaponOwner = Owner.GetBehaviour<IWeaponHolderBehaviour>();
        }

        public override void OnDestroy()
        {
            _driveBehaviour = null;
            _weaponOwner = null;
        }

        public override void OnHealthChanged(
            IEntityBehaviour from, HealthState oldState, HealthState newState)
        {
            // Discard damage
            if (oldState.Current >= newState.Current) return;

            IStatOwnerBehaviour statOwner = Owner.GetBehaviour<IStatOwnerBehaviour>();
            if (statOwner is null) return;

            IReadOnlyWeapon weapon = _weaponOwner?.CurrentWeapon;
            if (weapon?.Cooldown is null || _driveBehaviour is null) return;

            float weaponCooldown = weapon.Cooldown.DurationSeconds;
            float lowestValue = float.MaxValue;
            float highestValue = float.MinValue;

            StatType lowestType = 0;
            StatType highestType = 0;

            foreach (StatType type in _types)
            {
                float stat = statOwner.GetStat(type, type switch
                {
                    StatType.Damage => GetBaseDamage(weapon),
                    StatType.Speed => _driveBehaviour.DefaultSpeed,
                    StatType.RateOfFire =>
                        weaponCooldown <= math.EPSILON ? 0 : 1f / weaponCooldown,
                    _ => 0
                });

                if (lowestValue > stat)
                {
                    lowestValue = stat;
                    lowestType = type;
                }

                if (highestValue < stat)
                {
                    highestValue = stat;
                    highestType = type;
                }
            }

            if (highestType == lowestType) return;

            ItemStat increase = Config.GetStat("increase");
            ItemStat decrease = Config.GetStat("decrease");

            statOwner.AddStat(lowestType, increase.ValueType, increase.Value);
            statOwner.AddStat(highestType, decrease.ValueType, decrease.Value);
        }

        private float GetBaseDamage(IReadOnlyWeapon weapon)
        {
            if (weapon.UseAction is not ProjectileLaunchAction launch) return 0;

            DamageModuleBase[] damageModules = launch.Config.Prefab
                .GetComponentsInChildren<DamageModuleBase>();

            if (damageModules is not { Length: > 0 }) return 0;

            return damageModules.Max(x => x.MaxDamage);
        }
    }
}
