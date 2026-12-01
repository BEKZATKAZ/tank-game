using Tanks.Shared.Items.Data;
using Tanks.Shared.Weapons;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Items
{
    [RequireComponent(typeof(ItemOwnerBehaviour), typeof(WeaponHolderBehaviour))]
    public sealed class WeaponItemBehaviour : NetworkBehaviourExtended
    {
        [Inject] private readonly IWeaponFactory _weaponFactory;

        private IWeaponHolderBehaviour _weaponOwner;
        private IItemOwnerBehaviour _itemOwner;

        protected override void Awake()
        {
            base.Awake();

            _itemOwner = GetComponent<ItemOwnerBehaviour>();
            _weaponOwner = GetComponent<WeaponHolderBehaviour>();

            _itemOwner.PickedUp += OnItemPickedUp;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            _itemOwner.PickedUp -= OnItemPickedUp;
        }

        private void OnItemPickedUp(ItemPickedUp message)
        {
            IItemConfig config = message.ItemConfig;

            if (config.Category is not ItemCategory.Weapon) return;
            if (config.WeaponConfig is null) return;

            Weapon weapon = _weaponFactory.Create(config.WeaponConfig, _weaponOwner.MuzzlePoint);
            _weaponOwner.SwitchTo(weapon);
        }
    }
}
