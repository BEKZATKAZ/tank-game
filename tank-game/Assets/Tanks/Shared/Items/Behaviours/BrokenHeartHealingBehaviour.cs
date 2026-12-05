using Tanks.Shared.Effects;
using Tanks.Shared.Entities.Health;

namespace Tanks.Shared.Items.Behaviours
{
    [ItemBehaviour("broken-heart")]
    public sealed class BrokenHeartHealingBehaviour : ItemBehaviourBase
    {
        public override void OnPickup() => SetCanHeal(false);

        public override void OnDestroy()
        {
            if (Owner.GetInstanceCountOf(Config.Identifier) == 0) SetCanHeal(true);
        }

        private void SetCanHeal(bool canHeal)
        {
            Owner.GetBehaviour<IHealthBehaviour>().CanHeal = canHeal;
            Owner.GetBehaviour<IEffectOwnerBehaviour>().SetImmune(
                EffectType.Healing, canHeal == false);
        }
    }
}
