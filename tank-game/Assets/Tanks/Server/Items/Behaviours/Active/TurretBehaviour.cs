using Tanks.Server.Entities;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("faithful-turret")]
    public sealed class TurretBehaviour : DeployableItemBehaviourBase
    {
        public TurretBehaviour(IEntitySpawner spawner) : base(spawner)
        {
        }

        public override void OnActiveUse()
        {
            Spawn(GetAdjacentPosition(distance: 4));
        }
    }

    [ItemBehaviour("malfunctioning-turret")]
    public sealed class MalfunctioningTurretBehaviour : DeployableItemBehaviourBase
    {
        public MalfunctioningTurretBehaviour(IEntitySpawner spawner) : base(spawner)
        {
        }

        public override void OnActiveUse()
        {
            Spawn(GetAdjacentPosition(distance: 4));
        }
    }
}
