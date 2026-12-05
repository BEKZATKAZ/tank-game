using System.Linq;
using Tanks.Shared.Effects;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("raw-sponge")]
    public sealed class RawSpongeBehaviour : ItemBehaviourBase
    {
        public override void OnPickup()
        {
            IEffectOwnerBehaviour effects = Owner.GetBehaviour<IEffectOwnerBehaviour>();

            if (effects is null) return;

            foreach (EffectId id in effects.Entries.Keys.ToArray())
            {
                effects.RemoveEffect(id);
            }
        }
    }
}