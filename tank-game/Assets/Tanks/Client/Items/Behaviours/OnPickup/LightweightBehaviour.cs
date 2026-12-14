using Tanks.Shared.Driving;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Client.Items.OnPickup
{
    [ItemBehaviour("lightweight")]
    public sealed class LightweightBehaviour : ActiveItemBehaviourBase
    {
        public override void OnPickup()
        {
            Owner.GetBehaviour<TankDriveBehaviour>().SuppressTireTracks = true;
        }

        public override void OnDestroy()
        {
            if (Owner.GetInstanceCountOf(Config.Identifier) > 0) return;

            TankDriveBehaviour drive = Owner.GetBehaviour<TankDriveBehaviour>();

            if (drive) drive.SuppressTireTracks = false;
        }

        public override void OnActiveUse() { }
    }
}
