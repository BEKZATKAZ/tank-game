using Tanks.Shared.Entities;

namespace Tanks.Shared.Items.Behaviours.DamageBased
{
    [ItemBehaviour("lucky-shot")]
    public sealed class LuckyShotBehaviour : ItemBehaviourBase
    {
        private byte _hits;

        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            _hits = (byte)((_hits + 1) % 3);
            if (_hits != 0) return;

            float multiplier = Config.GetStat("damage").Value * 0.01f;
            damage += damage * multiplier;
        }
    }
}
