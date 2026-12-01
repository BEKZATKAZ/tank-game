using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.OnPickup;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public class StatsLightTests : ItemBehaviourTestBase<StatsLightBehaviour>
    {
        private readonly StatType[] _cycle =
        {
            StatType.Speed, StatType.Damage, StatType.Defense,
            StatType.RateOfFire, StatType.Resistance
        };

        protected override void InitializeConfig()
        {
            AddItemStat("interval", new ItemStat { Value = 9 });
            AddItemStat("speed-boost", new ItemStat { Value = 25, Type = ItemStatType.Percent });
            AddItemStat("damage-boost", new ItemStat { Value = 50, Type = ItemStatType.Percent });
            AddItemStat("defense-boost", new ItemStat { Value = 15 });
            AddItemStat("rate-of-fire-boost", new ItemStat { Value = 40, Type = ItemStatType.Percent });
            AddItemStat("resistance-boost", new ItemStat { Value = 5 });
        }

        [TestCase(0.001f)]
        [TestCase(0.02f)]
        public void Tick_FirstTick_StartsCycle(float tickDelta)
        {
            Behaviour.OnPickup();
            Behaviour.OnTick(0, tickDelta);

            MockOwner.GetBehaviour<IStatOwnerBehaviour>().Received(1)
                .AddStat(StatType.Speed, StatValueType.Percent, 25, 9);
        }

        [Test]
        public void Tick_CyclesInOrderAndRepeats()
        {
            string[] names = { "speed-boost", "damage-boost", "defense-boost", "rate-of-fire-boost", "resistance-boost" };
            IStatOwnerBehaviour stats = MockOwner.GetBehaviour<IStatOwnerBehaviour>();
            Behaviour.OnPickup();

            for (int i = 0; i < 11; i++)
            {
                stats.ClearReceivedCalls();
                Behaviour.OnTick(i * 9, 1);
                ItemStat boost = Config.GetStat(names[i % names.Length]);
                stats.Received(1).AddStat(_cycle[i % _cycle.Length], boost.ValueType, boost.Value, 9);
            }
        }

        [Test]
        public void Tick_BeforeInterval_DoesNotAdvance()
        {
            Behaviour.OnPickup();
            Behaviour.OnTick(0, 0.5f);
            IStatOwnerBehaviour stats = MockOwner.GetBehaviour<IStatOwnerBehaviour>();
            stats.ClearReceivedCalls();

            Behaviour.OnTick(17, 0.5f);
            stats.DidNotReceiveWithAnyArgs().AddStat(default, default, default, default);
            Behaviour.OnTick(18, 0.5f);
            stats.Received(1).AddStat(StatType.Damage, StatValueType.Percent, 50, 9);
        }

        [Test]
        public void Tick_RemovesPreviousBoostBeforeAddingNext()
        {
            IStatOwnerBehaviour stats = MockOwner.GetBehaviour<IStatOwnerBehaviour>();
            StatId id = StatIdGenerator.GenerateNext();
            stats.AddStat(Arg.Any<StatType>(), Arg.Any<StatValueType>(), Arg.Any<float>(), Arg.Any<float>()).Returns(id);
            Behaviour.OnPickup();
            Behaviour.OnTick(0, 1);
            stats.ClearReceivedCalls();

            Behaviour.OnTick(9, 1);

            Received.InOrder(() =>
            {
                stats.RemoveStat(id);
                stats.AddStat(StatType.Damage, StatValueType.Percent, 50, 9);
            });
        }

        [Test]
        public void Destroy_RemovesOnlyItsOwnActiveBoost()
        {
            IStatOwnerBehaviour stats = MockOwner.GetBehaviour<IStatOwnerBehaviour>();
            StatId firstId = StatIdGenerator.GenerateNext();
            StatId secondId = StatIdGenerator.GenerateNext();
            stats.AddStat(Arg.Any<StatType>(), Arg.Any<StatValueType>(),
                Arg.Any<float>(), Arg.Any<float>()).Returns(firstId, secondId);

            Behaviour.OnPickup();
            StatsLightBehaviour second = PickUpCopy();

            Behaviour.OnTick(0, 1);
            second.OnTick(0, 1);
            second.OnDestroy();

            stats.Received(1).RemoveStat(secondId);
            stats.DidNotReceive().RemoveStat(firstId);
        }

        [Test]
        public void Tick_OwnersHaveIndependentCycles()
        {
            IItemOwnerBehaviour other = Substitute.For<IItemOwnerBehaviour>();
            Behaviour.OnPickup();
            StatsLightBehaviour otherCopy = CreateInitializedBehaviour(other);
            otherCopy.OnPickup();
            Behaviour.OnTick(0, 1);
            Behaviour.OnTick(9, 1);
            otherCopy.OnTick(9, 1);

            other.GetBehaviour<IStatOwnerBehaviour>().Received(1)
                .AddStat(StatType.Speed, StatValueType.Percent, 25, 9);
        }
    }
}
