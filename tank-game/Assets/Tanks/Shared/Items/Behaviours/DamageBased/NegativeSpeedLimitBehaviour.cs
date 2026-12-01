using Tanks.Shared.Entities;

namespace Tanks.Shared.Items.Behaviours.DamageBased
{
    [ItemBehaviour("negative-speed-limit")]
    public sealed class NegativeSpeedLimitBehaviour : ItemBehaviourBase
    {
        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            if (target != Owner.Entity) return;
            float multiplier = Config.GetStat("decrease").Value * 0.01f;
            damage -= damage * multiplier;
        }
    }
}
