using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("dna-reconstruction")]
    public sealed class DNAReconstructionBehaviour : ItemBehaviourBase
    {
        private static readonly StatType[] _types =
        {
            StatType.Damage,
            StatType.Speed,
            StatType.Defense,
            StatType.Resistance,
            StatType.RateOfFire
        };

        private static readonly string[] _statNames =
        {
            "damage", "speed", "defense", "resistance", "rate-of-fire"
        };

        private IStatOwnerBehaviour _statOwner;
        private StatId? _boostId;
        private StatId? _penaltyId;

        public override void OnPickup()
        {
            _statOwner = Owner.GetBehaviour<IStatOwnerBehaviour>();
            if (_statOwner is null) return;

            int boostIndex = UnityEngine.Random.Range(0, _types.Length);
            int penaltyIndex = UnityEngine.Random.Range(0, _types.Length - 1);
            if (penaltyIndex >= boostIndex) penaltyIndex++;

            ItemStat boost = Config.GetStat(_statNames[boostIndex] + "-boost");
            ItemStat penalty = Config.GetStat(_statNames[penaltyIndex] + "-penalty");

            _boostId = _statOwner.AddStat(
                _types[boostIndex], boost.ValueType, boost.Value);
            _penaltyId = _statOwner.AddStat(
                _types[penaltyIndex], penalty.ValueType, penalty.Value);
        }

        public override void OnDestroy()
        {
            if (_boostId is StatId boostId) _statOwner.RemoveStat(boostId);
            if (_penaltyId is StatId penaltyId) _statOwner.RemoveStat(penaltyId);

            _boostId = null;
            _penaltyId = null;
        }
    }
}
