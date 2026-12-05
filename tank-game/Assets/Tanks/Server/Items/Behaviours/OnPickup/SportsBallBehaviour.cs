using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("sports-ball")]
    public sealed class SportsBallBehaviour : ItemBehaviourBase
    {
        public override void OnPickup()
        {
            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();
            StatType type = (StatType)Random.Range(0, (int)StatType.RateOfFire + 1);

            ItemStat boost = Config.GetStat("increase");
            stats.AddStat(type, boost.ValueType, boost.Value);
        }
    }
}