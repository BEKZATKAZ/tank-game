using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Weapons;

namespace Tanks.Shared.Items.Behaviours
{
    public abstract class ItemBehaviourBase
    {
        protected IItemOwnerBehaviour Owner { get; private set; }
        protected IItemConfig Config { get; private set; }

        public virtual void Initialize(IItemOwnerBehaviour owner, IItemConfig config)
        {
            Owner = owner;
            Config = config;
        }

        public virtual void OnTick(int tick, float tickDelta) { }
        public virtual void OnDestroy() { }
        public virtual void OnRemoved() { }
        public virtual void OnPickup() { }
        public virtual void OnFire(WeaponUsed message) { }

        public virtual void OnDealDamage(
            IEntityBehaviour target, ref float damage) { }

        public virtual void OnHealthChanged(
            IEntityBehaviour from, HealthState oldState, HealthState newState) { }
    }
}
