using System;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "UseWeapon",
        story: "Agent fires [Weapon] at [Target]",
        category: "Action/Combat",
        id: "64625638294f862c4cab58fdc8f52167")]
    public partial class UseWeaponAction : Action
    {
        [SerializeReference] public BlackboardVariable<WeaponHolderBehaviour> Weapon;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;

        private int? _lastShotId;
        private float _remainingDelay;

        protected override Status OnStart()
        {
            if (Weapon is null || Weapon.Value == false) return Status.Failure;

            float deltaTime = Time.deltaTime * Weapon.Value.GetDeltaMultiplier();
            _remainingDelay -= deltaTime;

            if (Target is null || Target.Value == false || _remainingDelay > 0)
            {
                Weapon.Value.WeaponTick(deltaTime, isHoldingDown: false, id: default);
                return Status.Success;
            }

            AgentNavigationComponent navigation = Navigation?.Value;
            bool isPlayer = Target.Value.GetComponent<ITeamParticipantBehaviour>() != null;
            bool settled = navigation && navigation.IsHoldingPosition &&
                math.lengthsq(Weapon.Value.Velocity.Linear) < 0.01f;

            if (navigation && (isPlayer || settled) &&
                navigation.Combat.CanFire(Weapon.Value, Target.Value))
            {
                _lastShotId ??= GameObject.GetEntityId().GetHashCode() * 10000;
                _lastShotId = _lastShotId.Value + 1;

                bool used = Weapon.Value.WeaponTick(
                    deltaTime: deltaTime,
                    isHoldingDown: true, id:
                    new ShotId(_lastShotId.Value));

                if (used) return Status.Success;

                IReadOnlyWeapon weapon = Weapon.Value.CurrentWeapon;
                
                if (weapon.Ammo.Current == 0 && weapon == Weapon.Value.DefaultWeapon)
                {
                    // Wait for cooldown
                    _remainingDelay = 2.5f;
                }

                return Status.Success;
            }

            Weapon.Value.WeaponTick(deltaTime, isHoldingDown: false, id: default);
            return Status.Success;
        }
    }
}
