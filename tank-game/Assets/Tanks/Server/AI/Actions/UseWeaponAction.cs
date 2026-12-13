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
        story: "Agent fires [Weapon] at [Target] after [FireDelaySeconds] seconds",
        category: "Action/Combat",
        id: "64625638294f862c4cab58fdc8f52167")]
    public partial class UseWeaponAction : Action
    {
        [SerializeReference] public BlackboardVariable<WeaponHolderBehaviour> Weapon;
        [SerializeReference] public BlackboardVariable<Transform> Target;

        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<float> FireDelaySeconds;
        [SerializeReference] public BlackboardVariable<bool> RequireAim = new(true);

        private BotCombat _stationaryCombat;
        private int? _lastShotId;
        private float _reloadDelay;
        private Transform _visibleTarget;
        private float? _fireAt;

        protected override Status OnStart()
        {
            if (Weapon is null || Weapon.Value == false) return Status.Failure;

            float deltaTime = Time.deltaTime * Weapon.Value.GetDeltaMultiplier();
            _reloadDelay -= deltaTime;

            if (IsReadyToFire(Weapon.Value) && _reloadDelay <= 0)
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
                    _reloadDelay = 2.5f;
                }

                return Status.Success;
            }

            Weapon.Value.WeaponTick(deltaTime, isHoldingDown: false, id: default);
            return Status.Success;
        }

        private bool IsReadyToFire(IWeaponHolderBehaviour weapon)
        {
            AgentNavigationComponent navigation = Navigation?.Value;
            Transform target = Target?.Value;

            BotCombat combat = navigation
                ? navigation.Combat
                : (_stationaryCombat ??= new BotCombat());

            bool visible = false;
            bool aimed = target &&
                combat.CanFire(weapon, target, out visible, RequireAim?.Value ?? true);

            return UpdateFireDelay(visible ? target : null, aimed, Time.time) &&
                (navigation == false ||
                 target.GetComponent<ITeamParticipantBehaviour>() != null ||
                 (navigation.IsHoldingPosition &&
                  math.lengthsq(weapon.Velocity.Linear) < 0.01f));
        }

        private bool UpdateFireDelay(Transform visibleTarget, bool aimed, float now)
        {
            if (_visibleTarget != visibleTarget)
            {
                _visibleTarget = visibleTarget;
                _fireAt = null;
            }

            if (visibleTarget == false || aimed == false) return false;

            _fireAt ??= now + Mathf.Max(0, FireDelaySeconds?.Value ?? 0);
            return now >= _fireAt.Value;
        }
    }
}
