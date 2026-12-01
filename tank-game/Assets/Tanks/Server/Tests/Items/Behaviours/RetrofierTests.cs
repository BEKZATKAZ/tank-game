using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.OnPickup;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class RetrofierTests : ItemBehaviourTestBase<RetrofierBehaviour>
    {
        private IDamageService _damage;

        protected override void InitializeConfig()
        {
            AddItemStat("first", new ItemStat { Value = 100 });
            AddItemStat("second", new ItemStat { Value = 100 });
        }

        protected override RetrofierBehaviour CreateBehaviour() =>
            new RetrofierBehaviour(_damage);

        public override void Setup()
        {
            _damage = Substitute.For<IDamageService>();
            base.Setup();
        }

        [Test]
        public void Pickups_KeepFirstBonusThenKillIgnoringDefense()
        {
            IStatOwnerBehaviour stats = MockOwner.Entity.GetBehaviour<IStatOwnerBehaviour>();

            ItemIdentifier id = Config.Identifier;
            MockOwner.GetInstanceCountOf(id).Returns(1);
            Behaviour.OnPickup();
            MockOwner.GetInstanceCountOf(id).Returns(2);
            PickUpCopy();
            MockOwner.GetInstanceCountOf(id).Returns(3);
            PickUpCopy();

            stats.Received(1).AddStat(StatType.Defense, StatValueType.Flat, Config.GetStat("first").Value);
            stats.Received(1).AddStat(StatType.Damage, StatValueType.Flat, 100);
            stats.DidNotReceiveWithAnyArgs().RemoveStat(default);
            _damage.Received(1).Damage(uint.MaxValue, MockOwner.Entity, includeStats: false);
        }
    }
}
