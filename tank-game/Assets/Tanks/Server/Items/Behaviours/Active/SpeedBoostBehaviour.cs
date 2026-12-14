using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("speed-boost")]
    public sealed class SpeedBoostBehaviour : ActiveItemBehaviourBase
    {
        private StatId? _boost;

        public override void OnActiveUse()
        {
            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();

            _boost = stats.AddStat(
                StatType.Speed,
                StatValueType.Percent,
                Config.GetStat("amount").Value,
                Config.GetStat("duration").Value);
        }

        public override void OnDestroy()
        {
            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();

            if (stats != null && _boost is StatId id) stats.RemoveStat(id);

            _boost = null;
        }
    }
}