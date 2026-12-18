using Tanks.Shared.Entities;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Data;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Playground.Triggers
{
    public sealed class PlaygroundWeaponTrigger : PlaygroundTrigger
    {
        [SerializeField] private WeaponConfig _weaponToGive;

        [Inject] private readonly IWeaponFactory _factory;

        protected override void OnTrigger(IEntityBehaviour entity)
        {
            IWeaponHolderBehaviour weaponHolder = entity.GetBehaviour<IWeaponHolderBehaviour>();

            if (weaponHolder is null) return;
            if (_weaponToGive == false)
            {
                weaponHolder.RemoveWeapons();
                return;
            }

            Weapon weapon = _factory.Create(_weaponToGive, weaponHolder.MuzzlePoint);
            weaponHolder.SetDefault(weapon);
            weaponHolder.SwitchToDefault();
        }
    }
}
