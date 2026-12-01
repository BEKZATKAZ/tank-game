using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Teams;
using Unity.Mathematics;

namespace Tanks.Shared.Items.Behaviours.DamageBased
{
    [ItemBehaviour("no-honor")]
    public sealed class NoHonorBehaviour : ItemBehaviourBase
    {
        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            if (target == Owner.Entity || damage <= 0) return;
            if (target.GetBehaviour<ITeamParticipantBehaviour>()?.State == null) return;
            if (target.GetBehaviour<IHealthBehaviour>().ServerState.Value.Current <= 0) return;

            float2 origin = Owner.Entity.Transform.WorldPosition;
            float2 direction = target.Transform.WorldPosition - origin;
            float alignment = math.dot(math.normalizesafe(direction), target.Transform.Right);
            if (alignment < math.cos(math.radians(45))) return;

            damage += damage * Config.GetStat("increase").Value * 0.01f;
        }
    }
}
