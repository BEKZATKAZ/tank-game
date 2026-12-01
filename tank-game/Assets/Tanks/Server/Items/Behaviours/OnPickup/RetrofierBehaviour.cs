using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Stats;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("retrofier")]
    public sealed class RetrofierBehaviour : ItemBehaviourBase
    {
        public RetrofierBehaviour(IDamageService damage) => _damage = damage;

        private readonly IDamageService _damage;

        public override void OnPickup()
        {
            int copies = Owner.GetInstanceCountOf(Config.Identifier);

            if (copies >= 3)
            {
                _damage.Damage(uint.MaxValue, Owner.Entity, includeStats: false);
                return;
            }

            Owner.Entity.GetBehaviour<IStatOwnerBehaviour>()?.AddStat(
                copies == 1 ? StatType.Defense : StatType.Damage,
                StatValueType.Flat, Config.GetStat(copies == 1 ? "first" : "second").Value);
        }
    }
}
