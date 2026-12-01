using Tanks.Core.Settings;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Client.Items.Behaviours.OnPickup
{
    [ItemBehaviour("retrofier")]
    public sealed class RetrofierBehaviour : ItemBehaviourBase
    {
        public RetrofierBehaviour(IFrameRateLimitService frameRate) => _frameRate = frameRate;
        private readonly IFrameRateLimitService _frameRate;
        public override void OnPickup()
        {
            if (Owner.IsLocalPlayer == false) return;
            int copies = Owner.GetInstanceCountOf(Config.Identifier);

            if (copies >= 3) _frameRate.RemoveLimit(Owner);
            else _frameRate.SetLimit(Owner, copies == 1 ? 20 : 15);
        }

        public override void OnHealthChanged(
            IEntityBehaviour from, HealthState oldState, HealthState newState)
        {
            if (newState.Current <= 0) _frameRate.RemoveLimit(Owner);
        }

        public override void OnDestroy()
        {
            _frameRate.RemoveLimit(Owner);
        }
    }
}
