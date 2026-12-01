using System.Linq;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Unity.Mathematics;

namespace Tanks.Server.Items.Behaviours.DamageBased
{
    [ItemBehaviour("negative-speed-limit")]
    public sealed class NegativeSpeedLimitBehaviour : ItemBehaviourBase
    {
        public NegativeSpeedLimitBehaviour(IDamageService damageService)
        {
            _damageService = damageService;
        }

        private readonly IDamageService _damageService;
        private float2 _lastPosition;
        private bool _shouldDamage;
        private bool _pickedUp;
        private int _copyIndex;

        public override void OnPickup()
        {
            _lastPosition = Owner.Transform.WorldPosition;

            _copyIndex = Owner.GetAllBehaviours()
                .OfType<NegativeSpeedLimitBehaviour>().TakeWhile(copy => copy != this)
                .Count();

            _pickedUp = true;
        }

        public override void OnDestroy() => _pickedUp = false;

        public override void OnTick(int tick, float tickDelta)
        {
            if (_pickedUp == false) return;

            TrackMovement();

            if (tick % 10 != 0) return;

            if (_shouldDamage)
            {
                uint damage = (uint)Config.GetStat("damage").Value;

                HealthEventId eventId = HealthEventId.Create(
                    GetType(), (tick, _copyIndex));

                _damageService.Damage(
                    damage, Owner.Entity, Owner.Entity, eventId, includeStats: false);
            }

            _shouldDamage = false;
        }

        private void TrackMovement()
        {
            float2 currentPosition = Owner.Transform.WorldPosition;

            float2 difference = currentPosition - _lastPosition;
            _lastPosition = currentPosition;
            float length = math.length(difference);

            // Prevent taking damage on teleports or little movement
            if (length <= 0.2f || length > 10) return;

            float2 direction = math.normalizesafe(difference);
            float dot = math.dot(direction, Owner.Transform.Right);

            // Only damage forward movement
            if (dot <= 0.75f) return;

            _shouldDamage = true;
        }
    }
}
