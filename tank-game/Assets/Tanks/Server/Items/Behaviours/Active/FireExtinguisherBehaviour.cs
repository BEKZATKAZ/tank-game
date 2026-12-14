using Tanks.Shared.Effects;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("fire-extinguisher")]
    public sealed class FireExtinguisherBehaviour : ActiveItemBehaviourBase
    {
        public override void OnPickup()
        {
            Owner.GetBehaviour<IEffectOwnerBehaviour>()?.SetImmune(EffectType.Burning, true);
        }

        public override void OnDestroy()
        {
            if (Owner.GetInstanceCountOf(Config.Identifier) > 0) return;

            Owner.GetBehaviour<IEffectOwnerBehaviour>()?.SetImmune(EffectType.Burning, false);
        }

        public override void OnActiveUse() { }
    }
}