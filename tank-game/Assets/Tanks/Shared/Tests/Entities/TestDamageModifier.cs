using Tanks.Shared.Entities;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Shared.Tests.Entities
{
    internal sealed class TestDamageModifier : ItemBehaviourBase
    {
        public TestDamageModifier(float multiplier, float bonus)
        {
            _multiplier = multiplier;
            _bonus = bonus;
        }

        private readonly float _multiplier;
        private readonly float _bonus;

        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            damage = damage * _multiplier + _bonus;
        }
    }
}
