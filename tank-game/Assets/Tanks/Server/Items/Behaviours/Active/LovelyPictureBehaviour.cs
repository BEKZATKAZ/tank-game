using System.Collections.Generic;
using System.Linq;
using Tanks.Server.Entities;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("lovely-picture")]
    public sealed class LovelyPictureBehaviour : ActiveItemBehaviourBase
    {
        private readonly Dictionary<StatId, (StatType Type, AppliedStat Entry)> _stats =
            new Dictionary<StatId, (StatType Type, AppliedStat Entry)>();

        private readonly Dictionary<EffectId, EffectEntry> _effects =
            new Dictionary<EffectId, EffectEntry>();

        private HealthState _health;

        public override void OnPickup()
        {
            CaptureStats(Owner.GetBehaviour<StatOwnerBehaviour>());
            CaptureEffects(Owner.GetBehaviour<EffectOwnerBehaviour>());
            _health = GetHealth().GetState();
        }

        public override void OnActiveUse()
        {
            if (_health.Current <= 0) return;

            IHealthBehaviour healthBehaviour = Owner.GetBehaviour<IHealthBehaviour>();
            IAuthoritativeHealth health = healthBehaviour.Require<IAuthoritativeHealth>();
            HealthState current = health.GetState();

            if (current.Current <= 0) return;

            RestoreStats(Owner.GetBehaviour<StatOwnerBehaviour>());
            RestoreEffects(Owner.GetBehaviour<EffectOwnerBehaviour>());
            if (healthBehaviour.CanHeal || _health.Current <= current.Current)
            {
                health.SetState(_health);
            }
        }

        private void CaptureStats(StatOwnerBehaviour stats)
        {
            _stats.Clear();

            foreach ((StatType type, StatId id, AppliedStat stat) in stats.GetAppliedStats())
            {
                if (stats.IsHeldStat(id)) continue;

                float elapsed = (stats.CurrentTick - stat.AppliedTick) * stats.TickDelta;
                float remaining = stat.Duration < 0 ? -1 : stat.Duration - elapsed;

                if (stat.Duration >= 0 && remaining <= 0) continue;

                _stats.Add(id, (type, new AppliedStat(
                    0, stat.Value, remaining, stat.ValueType)));
            }
        }

        private void CaptureEffects(EffectOwnerBehaviour effects)
        {
            _effects.Clear();

            foreach ((EffectId id, EffectEntry entry) in effects.Entries)
            {
                float elapsed = (effects.CurrentTick - entry.StartTick) *
                    effects.TickDelta;
                float remaining = entry.Duration - elapsed;

                if (remaining <= 0) continue;

                _effects.Add(id, new EffectEntry(
                    entry.Type, 0, remaining, entry.From, entry.Order));
            }
        }

        private void RestoreStats(StatOwnerBehaviour stats)
        {
            foreach (var (_, id, _) in stats.GetAppliedStats().ToArray())
            {
                if (_stats.ContainsKey(id) == false && stats.IsHeldStat(id) == false)
                {
                    stats.RemoveStat(id);
                }
            }

            foreach ((StatId id, (StatType type, AppliedStat stat)) in _stats)
            {
                stats.OverrideStat(id, type, stat.ValueType, stat.Value, stat.Duration);
            }
        }

        private void RestoreEffects(EffectOwnerBehaviour effects)
        {
            foreach (EffectId id in effects.Entries.Keys.ToArray())
            {
                if (_effects.ContainsKey(id) == false) effects.RemoveEffect(id);
            }

            foreach ((EffectId id, EffectEntry entry) in
                _effects.OrderBy(pair => pair.Value.Order))
            {
                IEntityBehaviour source = entry.From is { IsValid: true }
                    ? entry.From
                    : null;

                effects.OverrideEffect(id, entry.Type, entry.Duration, source);
            }
        }

        private IAuthoritativeHealth GetHealth()
        {
            return Owner.GetBehaviour<IHealthBehaviour>().Require<IAuthoritativeHealth>();
        }
    }
}
