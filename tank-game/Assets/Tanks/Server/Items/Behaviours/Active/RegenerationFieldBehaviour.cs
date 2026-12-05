using Tanks.Server.Entities;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("regeneration-field")]
    public sealed class RegenerationFieldBehaviour : DeployableItemBehaviourBase
    {
        public RegenerationFieldBehaviour(IEntitySpawner spawner) : base(spawner)
        {
        }

        public override void OnActiveUse()
        {
            Spawn(Owner.Transform.WorldPosition);
        }
    }
}
