using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class SpeedBoostTests : ItemBehaviourTestBase<SpeedBoostBehaviour>
    {
        protected override void InitializeConfig()
        {
            AddItemStat("amount",
                new ItemStat { Value = 25, Type = ItemStatType.Percent });

            AddItemStat("duration",
                new ItemStat { Value = 7, Type = ItemStatType.Seconds });
        }

        [Test]
        public void OnActiveUse_AppliesTimedSpeedBoostUntilItemIsDestroyed()
        {
            IStatOwnerBehaviour stats = Substitute.For<IStatOwnerBehaviour>();
            StatId boost = StatIdGenerator.GenerateNext();

            float amount = Config.GetStat("amount").Value;
            float duration = Config.GetStat("duration").Value;

            MockOwner.GetBehaviour<IStatOwnerBehaviour>().Returns(stats);
            stats.AddStat(StatType.Speed, StatValueType.Percent, amount, duration).Returns(boost);

            Behaviour.OnPickup();
            Behaviour.OnActiveUse();

            stats.Received(1).AddStat(StatType.Speed, StatValueType.Percent, amount, duration);
            stats.DidNotReceive().RemoveStat(Arg.Any<StatId>());

            Behaviour.OnDestroy();
            Behaviour.OnDestroy();

            stats.Received(1).RemoveStat(boost);
        }
    }
}
