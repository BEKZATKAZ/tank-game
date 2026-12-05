using Tanks.Server.Entities;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("force-shield")]
    public sealed class ForceShieldBehaviour : DeployableItemBehaviourBase
    {
        public ForceShieldBehaviour(IEntitySpawner spawner) : base(spawner) { }

        public override void OnActiveUse()
        {
            Spawn(Owner.Transform.WorldPosition);
        }
    }
}
