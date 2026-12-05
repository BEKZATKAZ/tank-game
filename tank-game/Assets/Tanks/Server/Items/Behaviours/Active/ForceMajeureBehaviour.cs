using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("force-majeure")]
    public sealed class ForceMajeureBehaviour : ActiveItemBehaviourBase
    {
        public override void OnActiveUse()
        {
            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();
            float duration = Config.GetStat("duration").Value;

            stats.AddStat(
                StatType.Defense, StatValueType.Flat,
                Config.GetStat("defense").Value, duration);

            stats.AddStat(
                StatType.Damage, StatValueType.Percent,
                Config.GetStat("damage").Value, duration);
        }
    }
}