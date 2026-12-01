using NSubstitute;
using NUnit.Framework;
using System.Linq;
using Tanks.Server.Items.Behaviours.OnFire;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Tests.Items;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public class TrueBalanceTests : ItemBehaviourTestBase<TrueBalanceBehaviour>
    {
        private IEntityService _entityService;
        private IDamageService _damageService;

        protected override void InitializeConfig()
        {
            AddItemStat("heal", new ItemStat { Value = 5 });
        }

        protected override TrueBalanceBehaviour CreateBehaviour()
        {
            _entityService = Substitute.For<IEntityService>();
            _damageService = Substitute.For<IDamageService>();
            return new TrueBalanceBehaviour(_entityService, _damageService);
        }

        [Test]
        public void OnFire_HealsOthers()
        {
            IEntityBehaviour[] allEntities = Enumerable
                .Range(0, 10)
                .Select(i =>
                {
                    IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
                    IItemOwnerBehaviour itemOwner = entity.GetBehaviour<IItemOwnerBehaviour>();

                    int count = i < 5 ? 1 : 0;
                    itemOwner.GetInstanceCountOf(Config.Identifier).Returns(count);

                    return entity;
                })
                .ToArray();

            _entityService.GetAllEntities().Returns(allEntities);

            Behaviour.OnFire(default);

            uint healAmount = (uint)Config.GetStat("heal").Value;

            for (int i = 0; i < allEntities.Length; i++)
            {
                IEntityBehaviour entity = allEntities[i];

                if (i >= 5) _damageService.Received(1).Heal(healAmount, entity);
                else _damageService.DidNotReceive().Heal(healAmount, entity);
            }
        }
    }
}
