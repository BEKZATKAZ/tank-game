using System.Linq;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;

namespace Tanks.Server.Items.Behaviours.OnFire
{
    [ItemBehaviour("diminishing-returns")]
    public sealed class DiminishingReturnsBehaviour : ItemBehaviourBase
    {
        private int _hits;
        private bool _startsBurningStack;

        public override void Initialize(
            IItemOwnerBehaviour owner,
            IItemConfig config)
        {
            base.Initialize(owner, config);

            _startsBurningStack = owner.GetAllBehaviours()
                .OfType<DiminishingReturnsBehaviour>().Any() == false;
        }

        public override void OnFire(WeaponUsed message)
        {
            IHealthBehaviour health = Owner.Entity.GetBehaviour<IHealthBehaviour>();

            if (health.ServerState.Value.Current <= Config.GetStat("threshold").Value) return;

            IEffectOwnerBehaviour effectOwner = Owner.Entity
                .GetBehaviour<IEffectOwnerBehaviour>();

            float duration = Config.GetStat("duration").Value;
            string producer = Config.Identifier.ToString();

            effectOwner.ApplyEffect(
                EffectType.Burning, duration, producer, Owner.Entity,
                restart: _startsBurningStack);
        }

        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            if (target == Owner.Entity || damage <= 0) return;
            if (target.GetBehaviour<ITeamParticipantBehaviour>()?.State == null) return;
            if (target.GetBehaviour<IHealthBehaviour>().ServerState.Value.Current <= 0) return;

            _hits = (_hits + 1) % 2;
            if (_hits != 0) return;

            damage += damage * Config.GetStat("increase").Value * 0.01f;
        }
    }
}
