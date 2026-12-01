using System;
using System.Linq;
using Tanks.Server.Weapons.Projectiles;
using Tanks.Shared.Driving;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles.Modules;
using Unity.Mathematics;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("re-reroll")]
    public sealed class ReRerollBehaviour : ItemBehaviourBase
    {
        private static readonly StatType[] _types =
            (StatType[])Enum.GetValues(typeof(StatType));

        private IWeaponHolderBehaviour _weaponOwner;
        private ITankDriveBehaviour _driveBehaviour;
        private StatId[] _statIds;
        private int? _lastTick;

        public override void OnPickup()
        {
            _driveBehaviour = Owner.GetBehaviour<ITankDriveBehaviour>();
            _weaponOwner = Owner.GetBehaviour<IWeaponHolderBehaviour>();
            _statIds = _types.Select(_ => StatIdGenerator.GenerateNext()).ToArray();
        }

        public override void OnDestroy()
        {
            if (_statIds is null) return;

            IStatOwnerBehaviour statOwner = Owner.GetBehaviour<IStatOwnerBehaviour>();

            foreach (StatId id in _statIds) statOwner?.RemoveStat(id);

            _statIds = null;
        }

        public override void OnTick(int tick, float tickDelta)
        {
            if (_statIds is null) return;

            float elapsed = _lastTick.HasValue
                ? (tick - _lastTick.Value) * tickDelta
                : float.PositiveInfinity;
            float intervalSeconds = Config.GetStat("interval").Value;

            if (elapsed < intervalSeconds) return;

            IStatOwnerBehaviour statOwner = Owner.GetBehaviour<IStatOwnerBehaviour>();
            if (statOwner is null) return;

            IReadOnlyWeapon weapon = _weaponOwner?.CurrentWeapon;
            if (weapon?.Cooldown is null || _driveBehaviour is null) return;

            float weaponCooldown = weapon.Cooldown.DurationSeconds;

            Span<float> newStats = stackalloc float[_types.Length];
            Span<float> currentStats = stackalloc float[_types.Length];
            Span<int> shuffledIndices = stackalloc int[_types.Length];
            int count = 0;
            _lastTick = tick;

            for (int i = 0; i < _statIds.Length; i++)
            {
                StatId id = _statIds[i];
                statOwner.RemoveStat(id);

                float baseValue = _types[i] switch
                {
                    StatType.Damage => GetBaseDamage(weapon),
                    StatType.Speed => _driveBehaviour.DefaultSpeed,
                    StatType.RateOfFire =>
                        weaponCooldown <= math.EPSILON ? 0 : 1f / weaponCooldown,
                    _ => 0
                };

                currentStats[i] = statOwner.GetStat(_types[i], baseValue);
                if (currentStats[i] == 0) continue;

                shuffledIndices[count] = i;
                newStats[count++] = currentStats[i];
            }

            ShuffleSpan(newStats[..count]);

            for (int i = 0; i < count; i++)
            {
                int index = shuffledIndices[i];
                StatId id = _statIds[index];
                statOwner.OverrideStat(
                    id, _types[index], StatValueType.Flat, newStats[i] - currentStats[index]);
            }
        }

        private void ShuffleSpan<T>(Span<T> span)
        {
            int n = span.Length;

            while (n > 1)
            {
                n--;
                int k = UnityEngine.Random.Range(0, n + 1);
                (span[n], span[k]) = (span[k], span[n]);
            }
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
