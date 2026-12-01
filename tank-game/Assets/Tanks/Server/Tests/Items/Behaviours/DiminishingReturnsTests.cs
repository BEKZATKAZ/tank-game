using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.OnFire;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Teams;
using Tanks.Shared.Tests.Entities;
using Tanks.Shared.Tests.Items;
using Tanks.Utils;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class DiminishingReturnsTests : ItemBehaviourTestBase<DiminishingReturnsBehaviour>
    {
        private IEntityBehaviour _target;

        protected override void InitializeConfig()
        {
            AddItemStat("threshold", new ItemStat { Value = 75 });
            AddItemStat("duration", new ItemStat { Value = 3 });
            AddItemStat("increase", new ItemStat { Value = 50 });
        }

        public override void Setup()
        {
            base.Setup();

            _target = CreateTarget();
        }

        [Test]
        public void DealDamage_EverySecondEventReceivesBonus()
        {
            Assert.That(Hit(_target), Is.EqualTo(100));
            Assert.That(Hit(_target), Is.EqualTo(Boosted(100)));
            Assert.That(Hit(_target), Is.EqualTo(100));
            Assert.That(Hit(_target), Is.EqualTo(Boosted(100)));
        }

        [Test]
        public void DealDamage_DifferentTargetsShareOwnerCounter()
        {
            IEntityBehaviour other = CreateTarget();

            Assert.That(Hit(_target), Is.EqualTo(100));
            Assert.That(Hit(other), Is.EqualTo(Boosted(100)));
        }

        [Test]
        public void DealDamage_OwnersHaveIndependentCounters()
        {
            IItemOwnerBehaviour other = Substitute.For<IItemOwnerBehaviour>();
            DiminishingReturnsBehaviour otherCopy = CreateInitializedBehaviour(other);

            Assert.That(Hit(_target), Is.EqualTo(100));
            Assert.That(Hit(_target, behaviour: otherCopy), Is.EqualTo(100));
            Assert.That(Hit(_target), Is.EqualTo(Boosted(100)));
            Assert.That(Hit(_target, behaviour: otherCopy), Is.EqualTo(Boosted(100)));
        }

        [Test]
        public void DealDamage_SelfDamageDoesNotAdvanceCounter()
        {
            Assert.That(Hit(MockOwner.Entity), Is.EqualTo(100));
            Assert.That(Hit(_target), Is.EqualTo(100));
        }

        [Test]
        public void DealDamage_NonPlayerDoesNotAdvanceCounter()
        {
            IEntityBehaviour crate = CreateTarget();
            crate.GetBehaviour<ITeamParticipantBehaviour>().Returns((ITeamParticipantBehaviour)null);

            Assert.That(Hit(crate), Is.EqualTo(100));
            Assert.That(Hit(_target), Is.EqualTo(100));
        }

        [TestCase(0)]
        [TestCase(-10)]
        public void DealDamage_DeadPlayerDoesNotAdvanceCounter(int health)
        {
            IEntityBehaviour dead = CreateTarget(health);

            Assert.That(Hit(dead), Is.EqualTo(100));
            Assert.That(Hit(_target), Is.EqualTo(100));
        }

        [TestCase(0)]
        [TestCase(-10)]
        public void DealDamage_NonPositiveDamageDoesNotAdvanceCounter(float amount)
        {
            Assert.That(Hit(_target, amount), Is.EqualTo(amount));
            Assert.That(Hit(_target), Is.EqualTo(100));
        }

        [Test]
        public void DealDamage_DamageServiceDispatchesOncePerEventAndBypassesRawDamage()
        {
            PickUpCopy();
            MockOwner.Entity.GetBehaviour<IItemOwnerBehaviour>().Returns(MockOwner);
            MockOwner.Entity.GetBehaviour<IStatOwnerBehaviour>().Returns((IStatOwnerBehaviour)null);
            _target.GetBehaviour<IStatOwnerBehaviour>().Returns((IStatOwnerBehaviour)null);
            TestDamageService service = new();

            for (int hit = 1; hit <= 4; hit++)
            {
                service.Damage(100, _target, MockOwner.Entity, includeStats: false);
                Assert.That(service.FullAmount, Is.EqualTo(100));

                service.Damage(100, _target, MockOwner.Entity);
                Assert.That(service.FullAmount, Is.EqualTo(hit % 2 == 0 ? Boosted(Boosted(100)) : 100));
            }
        }

        [TestCase(75, 0)]
        [TestCase(76, 1)]
        public void Fire_BurnsOnlyStrictlyAboveThreshold(int health, int applications)
        {
            MockOwner.Entity.GetBehaviour<IHealthBehaviour>().ServerState.Returns(
                new BindableProperty<HealthState>(new HealthState(health, 100)));

            Behaviour.OnFire(default);
            string producer = Config.Identifier.ToString();

            MockOwner.Entity
                .GetBehaviour<IEffectOwnerBehaviour>()
                .Received(applications)
                .ApplyEffect(EffectType.Burning, Config.GetStat("duration").Value,
                    producer, MockOwner.Entity, restart: true);
        }

        [Test]
        public void Fire_CopiesExtendOneBurningIdAndRestartItOnTheNextShot()
        {
            UnityEngine.GameObject gameObject = new UnityEngine.GameObject();

            try
            {
                EffectOwnerBehaviour effects =
                    gameObject.AddComponent<EffectOwnerBehaviour>();

                MockOwner.Entity.GetBehaviour<IEffectOwnerBehaviour>().Returns(effects);
                MockOwner.Entity.GetBehaviour<IHealthBehaviour>().ServerState.Returns(
                    new BindableProperty<HealthState>(new HealthState(100, 100)));

                DiminishingReturnsBehaviour second = PickUpCopy();
                float duration = Config.GetStat("duration").Value;

                Behaviour.OnFire(default);
                second.OnFire(default);
                EffectId id = System.Linq.Enumerable.Single(effects.Entries.Keys);

                Assert.That(effects.Entries[id].Duration, Is.EqualTo(duration * 2));

                effects.OnTick(1, 1);
                Behaviour.OnFire(default);
                second.OnFire(default);

                Assert.That(effects.Entries.Count, Is.EqualTo(1));
                Assert.That(effects.Entries[id].StartTick, Is.EqualTo(1));
                Assert.That(effects.Entries[id].Duration, Is.EqualTo(duration * 2));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(gameObject);
            }
        }

        [Test]
        public void DealDamage_DoesNotRequireOwnerServerFlag()
        {
            MockOwner.IsServer.Returns(false);
            Hit(_target);

            Assert.That(Hit(_target), Is.EqualTo(Boosted(100)));
        }

        private float Boosted(float damage) =>
            damage + damage * Config.GetStat("increase").Value * 0.01f;

        private float Hit(
            IEntityBehaviour target,
            float damage = 100,
            DiminishingReturnsBehaviour behaviour = null)
        {
            (behaviour ?? Behaviour).OnDealDamage(target, ref damage);
            return damage;
        }

        private static IEntityBehaviour CreateTarget(int health = 100)
        {
            IEntityBehaviour target = Substitute.For<IEntityBehaviour>();
            target.IsValid.Returns(true);
            target.GetBehaviour<IHealthBehaviour>().ServerState.Returns(
                new BindableProperty<HealthState>(new HealthState(health, 100)));
            target.GetBehaviour<ITeamParticipantBehaviour>().State.Returns(
                new PlayerState(1, "target", new TeamId(1)));
            return target;
        }
    }
}
