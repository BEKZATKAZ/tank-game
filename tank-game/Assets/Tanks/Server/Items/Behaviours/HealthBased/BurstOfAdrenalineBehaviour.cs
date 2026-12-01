using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.HealthBased
{
    [ItemBehaviour("burst-of-adrenaline")]
    public sealed class BurstOfAdrenalineBehaviour : ItemBehaviourBase
    {
        private bool _activated;

        public override void OnPickup()
        {
            IHealthBehaviour health = Owner.GetBehaviour<IHealthBehaviour>();
            if (health is null) return;

            TryActivate(health.ServerState.Value);
        }

        public override void OnHealthChanged(
            IEntityBehaviour from, HealthState oldState, HealthState newState)
        {
            TryActivate(newState);
        }

        private void TryActivate(HealthState state)
        {
            if (state.Current <= 0 || state.Current >= Config.GetStat("health-threshold").Value)
            {
                return;
            }

            if (_activated) return;

            IStatOwnerBehaviour statOwner = Owner.GetBehaviour<IStatOwnerBehaviour>();
            if (statOwner is null) return;

            float duration = Config.GetStat("duration").Value;
            ItemStat speed = Config.GetStat("speed-boost");
            ItemStat rateOfFire = Config.GetStat("rate-of-fire-boost");

            statOwner.AddStat(StatType.Speed, speed.ValueType, speed.Value, duration);
            statOwner.AddStat(
                StatType.RateOfFire, rateOfFire.ValueType, rateOfFire.Value, duration);

            _activated = true;
        }
    }
}
