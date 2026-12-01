using System.Linq;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Server.Items.Behaviours.OnPickup
{
    [ItemBehaviour("hibernation")]
    public sealed class HibernationBehaviour : ItemBehaviourBase
    {
        public HibernationBehaviour(IDamageService damage) => _damage = damage;

        private readonly IDamageService _damage;
        private IEffectOwnerBehaviour _effects;
        private EffectId _effectId;
        private bool _pending;

        public override void OnPickup()
        {
            _effects = Owner.Entity.GetBehaviour<IEffectOwnerBehaviour>();
            if (_effects is null) return;

            _effectId = _effects.ApplyEffect(
                EffectType.Frozen, Config.GetStat("duration").Value,
                Config.Identifier.ToString(), Owner.Entity, restart: true);

            _pending = true;
            _effects.Ended += OnEffectEnded;
            _effects.EntryEnded += OnEntryEnded;
        }

        private void OnEntryEnded(
            EffectId id,
            EffectType type,
            EffectEndReason reason)
        {
            if (id.Equals(_effectId) && reason != EffectEndReason.Expired)
            {
                Unsubscribe();
            }
        }

        private void OnEffectEnded(EffectType type, EffectEndReason reason)
        {
            if (type != EffectType.Frozen || _pending == false) return;

            HibernationBehaviour latest = Owner.GetAllBehaviours()
                .OfType<HibernationBehaviour>().LastOrDefault(copy => copy._pending);

            Unsubscribe();

            if (reason != EffectEndReason.Expired || latest != this) return;

            IHealthBehaviour health = Owner.Entity.GetBehaviour<IHealthBehaviour>();
            HealthState state = health.ServerState.Value;

            if (state.Current > 0) _damage.Heal(state.Max, Owner.Entity);
        }

        public override void OnDestroy() => Unsubscribe();

        private void Unsubscribe()
        {
            if (_pending == false) return;

            _pending = false;
            _effects.Ended -= OnEffectEnded;
            _effects.EntryEnded -= OnEntryEnded;
        }
    }
}
