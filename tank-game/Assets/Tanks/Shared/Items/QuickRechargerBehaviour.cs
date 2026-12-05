using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Weapons;

namespace Tanks.Shared.Items
{
    [ItemBehaviour("quick-recharger")]
    public sealed class QuickRechargerBehaviour : ActiveItemBehaviourBase
    {
        public override void OnActiveUse()
        {
            IWeaponHolderBehaviour holder = Owner.GetBehaviour<IWeaponHolderBehaviour>();

            if (holder?.CurrentWeapon is Weapon weapon) weapon.Recharge();
        }
    }
}
