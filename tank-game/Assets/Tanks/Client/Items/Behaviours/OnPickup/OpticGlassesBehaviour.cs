using Tanks.Client.Entities;
using Tanks.Client.Rendering;
using Tanks.Shared.Entities;
using Tanks.Shared.Items.Behaviours;

namespace Tanks.Client.Items.OnPickup
{
    [ItemBehaviour("optic-glasses")]
    public sealed class OpticGlassesBehaviour : ItemBehaviourBase
    {
        public OpticGlassesBehaviour(
            IClientEntityService entities, ICameraZoomService zoom)
        {
            _entities = entities;
            _zoom = zoom;
        }

        private readonly IClientEntityService _entities;
        private readonly ICameraZoomService _zoom;
        private bool _isApplied;

        public override void OnPickup()
        {
            _entities.Changed += OnPossessionChanged;
            UpdateZoom(_entities.GetPossessedEntity());
        }

        public override void OnDestroy()
        {
            _entities.Changed -= OnPossessionChanged;
            UpdateZoom(null);
        }

        private void OnPossessionChanged(
            IEntityBehaviour previous, IEntityBehaviour current)
        {
            UpdateZoom(current);
        }

        private void UpdateZoom(IEntityBehaviour possessed)
        {
            bool shouldApply = possessed is { IsValid: true } &&
                possessed == Owner.Entity;

            if (_isApplied == shouldApply) return;

            _isApplied = shouldApply;

            _zoom.ToggleZoom();
        }
    }
}
