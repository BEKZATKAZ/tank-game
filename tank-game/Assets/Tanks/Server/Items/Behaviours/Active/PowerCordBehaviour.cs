using System.Collections.Generic;
using System.Linq;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("power-cord")]
    public sealed class PowerCordBehaviour : ActiveItemBehaviourBase
    {
        private readonly List<(StatId Id, StatType Type)> _gains =
            new List<(StatId Id, StatType Type)>();

        public override void OnPickup() => Owner.PickedUp += OnItemPickedUp;
        public override void OnActiveUse() { }

        private void OnItemPickedUp(ItemPickedUp message)
        {
            if (message.NewBehaviours?.Contains(this) == true) return;

            StatType type = (StatType)Random.Range(0, (int)StatType.RateOfFire + 1);
            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();
            ItemStat boost = Config.GetStat("increase");
            StatId id = stats.AddStat(type, boost.ValueType, boost.Value);

            _gains.Add((id, type));
        }

        public override void OnDestroy()
        {
            Owner.PickedUp -= OnItemPickedUp;

            if (_gains.Count == 0) return;

            IStatOwnerBehaviour stats = Owner.GetBehaviour<IStatOwnerBehaviour>();
            ItemStat boost = Config.GetStat("increase");

            foreach ((StatId id, StatType type) in _gains)
            {
                if (stats.HasStat(id))
                {
                    stats.OverrideStat(id, type, boost.ValueType, boost.Value * 0.5f);
                }
            }

            _gains.Clear();
        }
    }
}
