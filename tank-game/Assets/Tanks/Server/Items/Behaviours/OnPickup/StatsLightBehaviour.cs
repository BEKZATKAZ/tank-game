using System.Collections.Generic;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("stats-light")]
    public sealed class StatsLightBehaviour : ItemBehaviourBase
    {
        private static readonly StatType[] _types =
        {
            StatType.Speed,
            StatType.Damage,
            StatType.Defense,
            StatType.RateOfFire,
            StatType.Resistance
        };

        private int _nextTypeIndex;
        private int? _lastTick;
        private StatId? _activeStatId;
        private bool _pickedUp;

        private bool TryGetBoost(StatType type, out ItemStat boost)
        {
            try
            {
                string name = type switch
                {
                    StatType.Damage => "damage-boost",
                    StatType.Speed => "speed-boost",
                    StatType.Defense => "defense-boost",
                    StatType.RateOfFire => "rate-of-fire-boost",
                    StatType.Resistance => "resistance-boost",
                    _ => null
                };

                if (name is null)
                {
                    boost = default;
                    return false;
                }

                boost = Config.GetStat(name);
                return true;
            }
            catch (KeyNotFoundException)
            {
                UnityEngine.Debug.LogWarningFormat("Boost not found for stat '{0}'", type);
                boost = default;
                return false;
            }
        }

        public override void OnPickup() => _pickedUp = true;

        public override void OnDestroy()
        {
            if (_activeStatId is StatId id)
            {
                Owner.GetBehaviour<IStatOwnerBehaviour>()?.RemoveStat(id);
            }

            _pickedUp = false;
        }

        public override void OnTick(int tick, float tickDelta)
        {
            if (_pickedUp == false) return;

            float elapsed = _lastTick.HasValue
                ? (tick - _lastTick.Value) * tickDelta
                : float.PositiveInfinity;
            float intervalSeconds = Config.GetStat("interval").Value;

            if (elapsed < intervalSeconds) return;

            IStatOwnerBehaviour statOwner = Owner.GetBehaviour<IStatOwnerBehaviour>();
            if (statOwner is null) return;

            StatType type = _types[_nextTypeIndex];

            if (TryGetBoost(type, out ItemStat boost))
            {
                if (_activeStatId is StatId id) statOwner.RemoveStat(id);

                _activeStatId = statOwner.AddStat(
                    type, boost.ValueType, boost.Value, intervalSeconds);
                _lastTick = tick;
            }

            _nextTypeIndex = (_nextTypeIndex + 1) % _types.Length;
        }
    }
}
