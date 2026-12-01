using NSubstitute;
using NUnit.Framework;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours.DamageBased;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Entities;

namespace Tanks.Shared.Tests.Items
{
    public sealed class LuckyShotTests : ItemBehaviourTestBase<LuckyShotBehaviour>
    {
        private const uint BASE_DAMAGE = 20;

        protected override void InitializeConfig()
        {
            AddItemStat("damage", new ItemStat { Value = 50 });
        }

        [Test]
        public void Damage_EveryThirdHit_CompoundsEachCopyBonus()
        {
            PickUpCopy();

            IEntityBehaviour target = Substitute.For<IEntityBehaviour>();
            MockOwner.Entity.GetBehaviour<IItemOwnerBehaviour>().Returns(MockOwner);
            MockOwner.Entity.GetBehaviour<IStatOwnerBehaviour>()
                .Returns((IStatOwnerBehaviour)null);
            target.IsValid.Returns(true);
            target.GetBehaviour<IStatOwnerBehaviour>()
                .Returns((IStatOwnerBehaviour)null);

            TestDamageService service = new TestDamageService();
            float multiplier = 1 + Config.GetStat("damage").Value * 0.01f;

            for (int hit = 1; hit <= 6; hit++)
            {
                service.Damage(BASE_DAMAGE, target, MockOwner.Entity);

                float expected = hit % 3 == 0
                    ? BASE_DAMAGE * multiplier * multiplier
                    : BASE_DAMAGE;

                Assert.That(service.FullAmount, Is.EqualTo(expected));
            }
        }

        [Test]
        public void LaterPickup_StartsItsOwnCounterAndFiringDoesNotAdvanceIt()
        {
            Hit(Behaviour);
            Hit(Behaviour);

            LuckyShotBehaviour laterCopy = PickUpCopy();

            Behaviour.OnFire(default);
            laterCopy.OnFire(default);

            float boosted = BASE_DAMAGE * (1 + Config.GetStat("damage").Value * 0.01f);

            Assert.That(Hit(Behaviour), Is.EqualTo(boosted));
            Assert.That(Hit(laterCopy), Is.EqualTo(BASE_DAMAGE));
            Assert.That(Hit(laterCopy), Is.EqualTo(BASE_DAMAGE));
            Assert.That(Hit(laterCopy), Is.EqualTo(boosted));
        }

        private static float Hit(LuckyShotBehaviour behaviour)
        {
            float damage = BASE_DAMAGE;

            behaviour.OnDealDamage(null, ref damage);
            return damage;
        }
    }
}
