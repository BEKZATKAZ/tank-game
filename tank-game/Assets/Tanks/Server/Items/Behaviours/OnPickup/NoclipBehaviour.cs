using System.Linq;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("noclip")]
    public sealed class NoclipBehaviour : ItemBehaviourBase
    {
        public NoclipBehaviour(IDamageService damage) => _damage = damage;

        private readonly IDamageService _damage;
        private Collider2D[] _wallBuffer;
        private IEffectOwnerBehaviour _effects;
        private bool _handlesExpiry;

        public override void OnPickup()
        {
            _effects = Owner.Entity.GetBehaviour<IEffectOwnerBehaviour>();
            if (_effects is null) return;

            _handlesExpiry = Owner.GetAllBehaviours().OfType<NoclipBehaviour>()
                .Any(copy => copy._handlesExpiry) == false;

            if (_handlesExpiry) _effects.Ended += OnEffectEnded;

            _effects.ApplyEffect(
                EffectType.Noclip, Config.GetStat("duration").Value,
                Config.Identifier.ToString(), Owner.Entity);
        }

        private void OnEffectEnded(EffectType type, EffectEndReason reason)
        {
            if (type == EffectType.Noclip && reason == EffectEndReason.Expired)
            {
                EliminateIfInsideWall();
            }
        }

        private void EliminateIfInsideWall()
        {
            IEntityBehaviour entity = Owner.Entity;

            float2 size = math.max(
                entity.Size * math.abs(entity.Transform.WorldScale), 0.001f) * 0.5f;

            _wallBuffer ??= new Collider2D[1];

            int count = Physics2D.OverlapBox(
                entity.Transform.WorldPosition, size, entity.Transform.WorldRotation.Degrees,
                new ContactFilter2D
                {
                    useLayerMask = true,
                    layerMask = 1,
                    useTriggers = false
                }, _wallBuffer);

            if (count == 0) return;

            int health = entity.GetBehaviour<IHealthBehaviour>().ServerState.Value.Current;

            if (health > 0) _damage.Damage((uint)health, entity, includeStats: false);
        }

        public override void OnDestroy()
        {
            if (_handlesExpiry == false) return;

            _effects.Ended -= OnEffectEnded;
            _handlesExpiry = false;
        }
    }
}
