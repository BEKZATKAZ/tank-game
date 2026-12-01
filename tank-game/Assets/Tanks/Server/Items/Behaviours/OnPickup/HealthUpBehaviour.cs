using Tanks.Server.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("health-up")]
    public sealed class HealthUpBehaviour : ItemBehaviourBase
    {
        public override void OnPickup()
        {
            IAuthoritativeHealth health = Owner
                .GetBehaviour<IHealthBehaviour>()
                .Require<IAuthoritativeHealth>();

            health.Heal((uint)Config.GetStat("health").Value);
        }
    }

    [ItemBehaviour("health-up-mini")]
    public sealed class HealthUpMiniBehaviour : ItemBehaviourBase
    {
        public override void OnPickup()
        {
            IAuthoritativeHealth health = Owner
                .GetBehaviour<IHealthBehaviour>()
                .Require<IAuthoritativeHealth>();

            health.Heal((uint)Config.GetStat("health").Value);
        }
    }
}
