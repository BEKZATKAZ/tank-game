using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.HealthBased
{
    [ItemBehaviour("broken-brick")]
    public sealed class BrokenBrickBehaviour : ItemBehaviourBase
    {
        private StatId? _boost;

        public override void OnHealthChanged(
            IEntityBehaviour from, HealthState oldState, HealthState newState)
        {
            if (newState.Current <= 0 || newState.Current >= oldState.Current) return;

            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();

            _boost ??= StatIdGenerator.GenerateNext();

            stats.OverrideStat(
                _boost.Value, StatType.Speed, StatValueType.Percent,
                Config.GetStat("increase").Value, Config.GetStat("duration").Value);
        }
    }
}