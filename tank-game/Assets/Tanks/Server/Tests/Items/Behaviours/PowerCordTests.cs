using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class PowerCordTests : ItemBehaviourTestBase<PowerCordBehaviour>
    {
        protected override void InitializeConfig()
        {
            AddItemStat("increase", new ItemStat { Value = 8, Type = ItemStatType.Flat });
        }

        [Test]
        public void Replacement_RetainsHalfOfGainsAndStopsListening()
        {
            IStatOwnerBehaviour stats = Substitute.For<IStatOwnerBehaviour>();
            StatId id = StatIdGenerator.GenerateNext();
            ItemStat boost = Config.GetStat("increase");
            StatType rolled = default;

            MockOwner.GetBehaviour<IStatOwnerBehaviour>().Returns(stats);
            stats.HasStat(id).Returns(true);
            stats.AddStat(Arg.Any<StatType>(), boost.ValueType, boost.Value)
                .Returns(call =>
                {
                    rolled = call.ArgAt<StatType>(0);
                    return id;
                });

            Behaviour.OnPickup();
            MockOwner.PickedUp += Raise.Event<System.Action<ItemPickedUp>>(default(
                ItemPickedUp));
            Behaviour.OnDestroy();
            MockOwner.PickedUp += Raise.Event<System.Action<ItemPickedUp>>(default(
                ItemPickedUp));

            stats.Received(1).AddStat(rolled, boost.ValueType, boost.Value);
            stats.Received(1).OverrideStat(id, rolled, boost.ValueType, boost.Value / 2);
        }
    }
}
