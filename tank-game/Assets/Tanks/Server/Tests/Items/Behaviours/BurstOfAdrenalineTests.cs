using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.HealthBased;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;
using UnityEngine;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public class BurstOfAdrenalineTests : ItemBehaviourTestBase<BurstOfAdrenalineBehaviour>
    {
        protected override void InitializeConfig()
        {
            AddItemStat("health-threshold", new ItemStat { Value = 20 });
            AddItemStat("duration", new ItemStat { Value = 7.5f });
            AddItemStat("speed-boost", new ItemStat { Value = 50, Type = ItemStatType.Percent });
            AddItemStat("rate-of-fire-boost", new ItemStat { Value = 50, Type = ItemStatType.Percent });
        }

        [TestCase(1)]
        [TestCase(19)]
        public void HealthChanged_BelowThreshold_AppliesTemporaryBoosts(int health)
        {
            Behaviour.OnHealthChanged(null, new HealthState(100, 100), new HealthState(health, 100));

            AssertBoosts(MockOwner);
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(20)]
        [TestCase(100)]
        public void HealthChanged_DeadOrAboveThreshold_DoesNothing(int health)
        {
            Behaviour.OnHealthChanged(null, default, new HealthState(health, 100));

            MockOwner.GetBehaviour<IStatOwnerBehaviour>().DidNotReceiveWithAnyArgs()
                .AddStat(default, default, default, default);
        }

        [Test]
        public void Pickup_AlreadyLowHealth_ActivatesImmediately()
        {
            MockOwner.GetBehaviour<IHealthBehaviour>().ServerState.Value.Returns(new HealthState(19, 100));

            Behaviour.OnPickup();

            AssertBoosts(MockOwner);
        }

        [Test]
        public void HealthChanged_RepeatedDamageAndHealing_ActivatesOnlyOnce()
        {
            MockOwner.GetBehaviour<IHealthBehaviour>().ServerState.Value.Returns(new HealthState(19, 100));
            Behaviour.OnPickup();
            Behaviour.OnHealthChanged(null, new HealthState(19, 100), new HealthState(10, 100));
            Behaviour.OnHealthChanged(null, new HealthState(10, 100), new HealthState(100, 100));
            Behaviour.OnHealthChanged(null, new HealthState(100, 100), new HealthState(19, 100));

            AssertBoosts(MockOwner);
        }

        [Test]
        public void HealthChanged_OwnersActivateIndependently()
        {
            IItemOwnerBehaviour other = Substitute.For<IItemOwnerBehaviour>();
            BurstOfAdrenalineBehaviour otherCopy = CreateInitializedBehaviour(other);

            Behaviour.OnHealthChanged(null, default, new HealthState(19, 100));
            otherCopy.OnHealthChanged(null, default, new HealthState(19, 100));

            AssertBoosts(MockOwner);
            AssertBoosts(other);
        }

        [Test]
        public void Pickup_AdditionalCopyCanActivateIndependently()
        {
            MockOwner.GetBehaviour<IHealthBehaviour>().ServerState.Value
                .Returns(new HealthState(19, 100));

            Behaviour.OnPickup();
            PickUpCopy();

            AssertBoosts(MockOwner, copies: 2);
        }

        [Test]
        public void Boosts_RealStats_ExpireAndDoNotReactivate()
        {
            GameObject target = new GameObject();
            StatTypeParametersConfig parameters = ScriptableObject.CreateInstance<StatTypeParametersConfig>();

            try
            {
                StatOwnerBehaviour stats = target.AddComponent<StatOwnerBehaviour>();
                stats.Config = parameters;
                MockOwner.GetBehaviour<IStatOwnerBehaviour>().Returns(stats);

                Behaviour.OnHealthChanged(null, default, new HealthState(19, 100));

                Assert.That(stats.GetStat(StatType.Speed, 10), Is.EqualTo(15));
                Assert.That(stats.GetStat(StatType.RateOfFire, 2), Is.EqualTo(3));
                stats.OnTick(14, 0.5f);
                Assert.That(stats.GetStat(StatType.Speed, 10), Is.EqualTo(15));
                stats.OnTick(15, 0.5f);
                Assert.That(stats.GetStat(StatType.Speed, 10), Is.EqualTo(10));
                Assert.That(stats.GetStat(StatType.RateOfFire, 2), Is.EqualTo(2));

                Behaviour.OnHealthChanged(null, default, new HealthState(10, 100));
                Assert.That(stats.GetStat(StatType.Speed, 10), Is.EqualTo(10));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(parameters);
            }
        }

        private void AssertBoosts(IItemOwnerBehaviour owner, int copies = 1)
        {
            IStatOwnerBehaviour stats = owner.GetBehaviour<IStatOwnerBehaviour>();
            stats.Received(copies).AddStat(StatType.Speed, StatValueType.Percent, 50, 7.5f);
            stats.Received(copies).AddStat(StatType.RateOfFire, StatValueType.Percent, 50, 7.5f);
        }
    }
}
