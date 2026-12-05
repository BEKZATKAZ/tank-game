using Tanks.Server.Entities;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("dummy-speaker")]
    public sealed class DummySpeakerBehaviour : DeployableItemBehaviourBase
    {
        public DummySpeakerBehaviour(IEntitySpawner spawner) : base(spawner) { }

        public override void OnActiveUse()
        {
            Spawn(GetAdjacentPosition(distance: 3));
        }
    }
}
