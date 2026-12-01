using System;
using System.Linq;
using Tanks.Server.Weapons.Projectiles;
using Tanks.Shared.Adapters;
using Tanks.Shared.Driving;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles.Modules;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("chilling-couch")]
    public sealed class ChillingCouchBehaviour : ItemBehaviourBase
    {
        private static readonly StatType[] _types =
            (StatType[])Enum.GetValues(typeof(StatType));

        private float2 _position;
        private Angle _rotation;
        private float _elapsed;

        public override void OnPickup()
        {
            _position = Owner.Transform.WorldPosition;
            _rotation = Owner.Transform.WorldRotation;
        }

        public override void OnTick(int tick, float tickDelta)
        {
            float2 position = Owner.Transform.WorldPosition;
            Angle rotation = Owner.Transform.WorldRotation;

            bool moved = math.distancesq(_position, position) > 0.000001f ||
                math.abs(Mathf.DeltaAngle(_rotation.Degrees, rotation.Degrees)) > 0.01f;

            _position = position;
            _rotation = rotation;
            _elapsed = moved ? 0 : _elapsed + tickDelta;

            float interval = Config.GetStat("interval").Value;
            if (interval <= 0 || _elapsed < interval) return;

            _elapsed %= interval;

            IStatOwnerBehaviour stats = Owner.Entity
                .GetBehaviour<IStatOwnerBehaviour>();

            if (stats == null) return;

            StatType? highest = null;
            float highestValue = float.NegativeInfinity;

            foreach (StatType type in _types)
            {
                float value = stats.GetStat(type, GetBaseValue(type));
                if (value >= stats.GetMaximum(type) || value <= highestValue) continue;
                highest = type;
                highestValue = value;
            }

            if (highest.HasValue == false) return;

            float increase = Config.GetStat("increase").Value;
            stats.AddStat(highest.Value, StatValueType.Flat, increase);
        }

        private float GetBaseValue(StatType type)
        {
            if (type == StatType.Speed)
            {
                ITankDriveBehaviour drive = Owner.Entity
                    .GetBehaviour<ITankDriveBehaviour>();

                return drive?.DefaultSpeed ?? 0;
            }

            IReadOnlyWeapon weapon = Owner.Entity
                .GetBehaviour<IWeaponHolderBehaviour>()?.CurrentWeapon;

            if (type == StatType.RateOfFire)
            {
                float cooldown = weapon?.Cooldown.DurationSeconds ?? 0;
                return cooldown > 0 ? 1 / cooldown : 0;
            }

            if (type != StatType.Damage || weapon?.UseAction is not ProjectileLaunchAction launch)
            {
                return 0;
            }

            DamageModuleBase[] modules = launch.Config.Prefab
                .GetComponentsInChildren<DamageModuleBase>();

            return modules.Length == 0 ? 0 : modules.Max(x => (float)x.MaxDamage);
        }
    }
}
