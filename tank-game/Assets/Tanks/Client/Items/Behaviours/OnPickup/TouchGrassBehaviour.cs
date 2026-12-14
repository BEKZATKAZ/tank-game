using Tanks.Shared.Driving;
using Tanks.Shared.Items.Behaviours;
using UnityEngine;

namespace Tanks.Client.Items.OnPickup
{
    [ItemBehaviour("touch-grass")]
    public sealed class TouchGrassBehaviour : ItemBehaviourBase
    {
        public override void OnPickup()
        {
            TankDriveBehaviour drive = Owner.GetBehaviour<TankDriveBehaviour>();

            drive.StyleTireTracks(new Color(0.26f, 0.68f, 0.28f),
                Config.GetStat("lifetime").Value);
        }
    }
}
