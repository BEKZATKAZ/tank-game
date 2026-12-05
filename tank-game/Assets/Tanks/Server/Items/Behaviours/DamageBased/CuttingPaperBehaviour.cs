using Tanks.Shared.Entities;
using Tanks.Shared.Items.Behaviours;
using Unity.Mathematics;

namespace Tanks.Server.Items.Behaviours.DamageBased
{
    [ItemBehaviour("cutting-paper")]
    public sealed class CuttingPaperBehaviour : ItemBehaviourBase
    {
        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            float distance = math.distance(
                Owner.Transform.WorldPosition, target.Transform.WorldPosition);

            if (distance <= Config.GetStat("radius").Value)
            {
                damage *= 1 + Config.GetStat("increase").Value * 0.01f;
            }
        }
    }
}