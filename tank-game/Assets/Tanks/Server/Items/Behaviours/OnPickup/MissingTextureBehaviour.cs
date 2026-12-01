using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("missing-texture")]
    public sealed class MissingTextureBehaviour : ItemBehaviourBase
    {
        public MissingTextureBehaviour(IDamageService damageService)
        {
            _damageService = damageService;
        }

        private readonly IDamageService _damageService;

        public override void OnPickup()
        {
            int count = Owner.GetInstanceCountOf(Config.Identifier);

            if (count < 2) return;

            _damageService.Damage(uint.MaxValue, Owner.Entity, Owner.Entity, includeStats: false);
        }
    }
}
