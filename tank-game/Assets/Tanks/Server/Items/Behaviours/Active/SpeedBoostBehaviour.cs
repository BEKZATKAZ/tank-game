using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("speed-boost")]
    public sealed class SpeedBoostBehaviour : ActiveItemBehaviourBase
    {
        private StatId? _boost;

        public override void OnPickup()
        {
            StatOwnerBehaviour stats = Owner.GetBehaviour<StatOwnerBehaviour>();

            _boost = stats.AddHeldStat(
                StatType.Speed, StatValueType.Percent, Config.GetStat("amount").Value);
        }

        public override void OnDestroy()
        {
            StatOwnerBehaviour stats = Owner.GetBehaviour<StatOwnerBehaviour>();

            if (stats && _boost is StatId id) stats.RemoveStat(id);

            _boost = null;
        }

        public override void OnActiveUse() { }
    }
}