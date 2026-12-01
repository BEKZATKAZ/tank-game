using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.OnPickup;
using Tanks.Shared.Adapters;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;
using Unity.Mathematics;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class ChillingCouchTests : ItemBehaviourTestBase<ChillingCouchBehaviour>
    {
        private IStatOwnerBehaviour _stats;
        private Dictionary<StatType, float> _values;

        protected override void InitializeConfig()
        {
            AddItemStat("interval", new ItemStat { Value = 10 });
            AddItemStat("increase", new ItemStat { Value = 1 });
        }

        public override void Setup()
        {
            base.Setup();
            MockOwner.IsServer.Returns(true);
            MockOwner.Transform.WorldPosition.Returns(float2.zero);
            MockOwner.Transform.WorldRotation.Returns(Angle.FromDegrees(0));
            _stats = MockOwner.Entity.GetBehaviour<IStatOwnerBehaviour>();
            _values = new()
            {
                [StatType.Damage] = 30,
                [StatType.Speed] = 10,
                [StatType.Defense] = 20,
                [StatType.Resistance] = 5,
                [StatType.RateOfFire] = 3
            };

            _stats.GetStat(Arg.Any<StatType>(), Arg.Any<float>())
                .Returns(args => _values[(StatType)args[0]]);
            _stats.GetMaximum(Arg.Any<StatType>()).Returns(100);
            Behaviour.OnPickup();
        }

        [Test]
        public void Tick_WaitsFullIntervalForEachCopy()
        {
            ChillingCouchBehaviour second = PickUpCopy();

            Behaviour.OnTick(9, 9);
            second.OnTick(9, 9);
            _stats.DidNotReceiveWithAnyArgs().AddStat(default, default, default, default);

            Behaviour.OnTick(10, 1);
            second.OnTick(10, 1);

            _stats.Received(2).AddStat(
                StatType.Damage, StatValueType.Flat, Config.GetStat("increase").Value);
        }

        [Test]
        public void Tick_SkipsHighestWhenCapped()
        {
            _stats.GetMaximum(StatType.Damage).Returns(30);
            Behaviour.OnTick(10, 10);

            _stats.Received(1).AddStat(StatType.Defense, StatValueType.Flat, Config.GetStat("increase").Value);
        }

        [Test]
        public void Tick_BodyRotationResetsProgress()
        {
            Behaviour.OnTick(9, 9);
            MockOwner.Transform.WorldRotation.Returns(Angle.FromDegrees(1));
            Behaviour.OnTick(10, 1);
            Behaviour.OnTick(19, 9);

            _stats.DidNotReceiveWithAnyArgs().AddStat(default, default, default, default);

            Behaviour.OnTick(20, 1);

            _stats.Received(1).AddStat(StatType.Damage, StatValueType.Flat, Config.GetStat("increase").Value);
        }

        [Test]
        public void Tick_AllStatsCapped_DoesNotAddAnything()
        {
            _stats.GetMaximum(Arg.Any<StatType>()).Returns(args => _values[(StatType)args[0]]);
            Behaviour.OnTick(10, 10);

            _stats.DidNotReceiveWithAnyArgs().AddStat(default, default, default, default);
        }
    }
}
