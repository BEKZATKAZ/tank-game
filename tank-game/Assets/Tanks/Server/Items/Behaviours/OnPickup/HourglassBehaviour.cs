using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("hourglass")]
    public sealed class HourglassBehaviour : ItemBehaviourBase
    {
        private float _elapsed;

        public override void OnTick(int tick, float tickDelta)
        {
            float interval = Config.GetStat("interval").Value;

            _elapsed += tickDelta;

            if (_elapsed < interval) return;

            _elapsed -= interval;
            int count = (int)StatType.RateOfFire + 1;
            int first = Random.Range(0, count);
            int second = (first + Random.Range(1, count)) % count;
            ItemStat boost = Config.GetStat("increase");
            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();

            stats.AddStat((StatType)first, boost.ValueType, boost.Value);
            stats.AddStat((StatType)second, boost.ValueType, boost.Value);
        }
    }
}