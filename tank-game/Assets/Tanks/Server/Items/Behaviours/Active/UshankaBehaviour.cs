using Tanks.Shared.Effects;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("ushanka")]
    public sealed class UshankaBehaviour : ActiveItemBehaviourBase
    {
        public override void OnPickup()
        {
            Owner.GetBehaviour<IEffectOwnerBehaviour>().SetImmune(EffectType.Frozen, true);
        }

        public override void OnDestroy()
        {
            if (Owner.GetInstanceCountOf(Config.Identifier) > 0) return;

            Owner.GetBehaviour<IEffectOwnerBehaviour>()?.SetImmune(EffectType.Frozen, false);
        }

        public override void OnActiveUse() { }
    }
}