using System.Linq;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Weapons;

namespace Tanks.Server.Items.Behaviours.OnFire
{
    [ItemBehaviour("true-balance")]
    public sealed class TrueBalanceBehaviour : ItemBehaviourBase
    {
        public TrueBalanceBehaviour(
            IEntityService entityService,
            IDamageService damageService)
        {
            _entityService = entityService;
            _damageService = damageService;
        }

        private readonly IEntityService _entityService;
        private readonly IDamageService _damageService;

        public override void OnFire(WeaponUsed message)
        {
            uint healStat = (uint)(Config.GetStat("heal").Value);

            foreach (IEntityBehaviour entity in _entityService.GetAllEntities())
            {
                IItemOwnerBehaviour statOwner = entity.GetBehaviour<IItemOwnerBehaviour>();

                // Players with this item are not affected
                if (statOwner is null ||
                    statOwner.GetInstanceCountOf(Config.Identifier) > 0) continue;

                _damageService.Heal(healStat, entity);
            }
        }
    }
}
