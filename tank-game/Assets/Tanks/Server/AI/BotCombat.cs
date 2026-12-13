using System;
using System.Collections.Generic;
using Tanks.Server.AI.Navigation;
using Tanks.Server.Weapons.Projectiles;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI
{
    public sealed class BotCombat
    {
        public BotCombat()
        {
            _projectiles = new BotProjectileSafety(this);
        }

        private readonly BotProjectileSafety _projectiles;
        private const float MAX_RANGE = 20;
        private const float CRATE_STOP_DISTANCE = 3;
        private const int SOLID_LAYERS = (1 << 0) | (1 << 3) | (1 << 6);

        private readonly List<RaycastHit2D> _hits = new List<RaycastHit2D>();
        private Rigidbody2D _body;

        public void Initialize(Rigidbody2D body)
        {
            _body = body;
        }

        public bool TryFindRetreat(
            AgentNavigationComponent navigation, float2 threat, out float2 destination)
        {
            float2 position = navigation.Position;
            float2 away = math.normalizesafe(position - threat,
                -((float3)navigation.transform.right).xy);
            float2 side = new float2(-away.y, away.x);
            Span<float2> route = stackalloc float2[AgentNavigationComponent.WaypointCapacity];

            for (int index = 0; index < 3; index++)
            {
                int offset = index == 0 ? 0 : index == 1 ? -1 : 1;
                float2 direction = math.normalize(away + side * offset);
                destination = position + direction * NavigationGridService.NODE_SIZE;

                if (AgentRoutePlanner.IsClear(position, destination) == false) continue;
                if (navigation.Travel is null ||
                    navigation.Travel.Build(position, destination, route, true, false)
                        .NodeCount > 0) return true;
            }

            destination = default;
            return false;
        }

        public Transform FindAim(EntityBehaviour agent, Transform goal)
        {
            if (goal == false || agent == false) return null;

            float2 origin = agent.Transform.WorldPosition;
            float2 delta = ((float3)goal.position).xy - origin;
            float2 direction = math.normalizesafe(delta);
            float distance = math.min(MAX_RANGE, math.length(delta));
            RaycastHit2D hit = Cast(origin, direction, distance, agent.transform);

            if (hit.collider == false && _body && distance > 0 &&
                goal.TryGetComponent(out PickupBehaviour _))
            {
                _body.Cast(direction, SolidFilter(), _hits, distance);
                RaycastHit2D blocker = FindNearest(agent.transform);
                if (blocker.collider && blocker.collider.TryGetComponent(out ICrateBehaviour _))
                {
                    hit = blocker;
                }
            }

            Transform target = hit.collider ? hit.collider.transform : goal;
            return CanAttack(agent, target) ? target : null;
        }

        public static bool CanAttack(IEntityBehaviour agent, Transform target)
        {
            if (target == false ||
                target.TryGetComponent(out IHealthBehaviour health) == false ||
                health.Entity is null || health.Entity == agent ||
                health.ServerState.Value.Current <= 0)
            {
                return false;
            }

            if (agent.GetBehaviour<ITeamParticipantBehaviour>() is null &&
                agent.GetBehaviour<SpawnableEntity>() is SpawnableEntity spawnable &&
                spawnable.SpawnedBy is null)
            {
                return false;
            }

            return IsTeammate(agent, health.Entity) == false;
        }

        public static bool IsTeammate(IEntityBehaviour agent, IEntityBehaviour other)
        {
            ITeamParticipantBehaviour participant =
                agent.GetBehaviour<ITeamParticipantBehaviour>();

            if (participant is null)
            {
                IEntityBehaviour spawner = agent.GetBehaviour<SpawnableEntity>()?.SpawnedBy;
                if (spawner is not null && spawner == other) return true;

                participant = spawner?.GetBehaviour<ITeamParticipantBehaviour>();
            }

            Team team = participant?.BelongsTo;
            return team != null && team ==
                other.GetBehaviour<ITeamParticipantBehaviour>()?.BelongsTo;
        }

        public bool TryGetFiringPosition(
            IWeaponHolderBehaviour weapon, Transform aim, out bool retreat)
        {
            return TryGetFiringPosition(weapon, aim, out retreat, out _);
        }

        private bool TryGetFiringPosition(
            IWeaponHolderBehaviour weapon,
            Transform aim,
            out bool retreat,
            out bool visible)
        {
            retreat = false;
            visible = false;
            if (weapon?.MuzzlePoint is null || weapon.CurrentWeapon is null ||
                CanAttack(weapon.Entity, aim) == false) return false;

            float2 muzzle = weapon.MuzzlePoint.WorldPosition;
            float2 delta = ((float3)aim.position).xy - muzzle;
            float2 direction = math.normalizesafe(delta);
            RaycastHit2D hit = Cast(muzzle, direction, MAX_RANGE,
                weapon.Entity.GetBehaviour<Transform>());

            if (hit.collider == false || hit.collider.transform != aim) return false;

            visible = true;

            ProjectileLaunchAction launch = weapon.CurrentWeapon.UseAction
                as ProjectileLaunchAction;

            float radius = launch is null ? 0 : _projectiles.GetBlastRadius(launch.Config);

            if (radius <= 0 && hit.distance > CRATE_STOP_DISTANCE &&
                aim.TryGetComponent(out ICrateBehaviour _))
            {
                return false;
            }

            if (launch is null) return true;

            float reach = launch.Config.Prefab.Speed * launch.Config.Prefab.LifeTime;
            if (hit.distance > reach + radius + launch.Config.Prefab.Radius) return false;

            retreat = radius > 0 && _projectiles.IsBlastSafe(weapon.Entity, hit.point, radius) == false;
            if (retreat == false && radius > 0)
            {
                bool reachesTarget = _projectiles.CheckLaunch(
                    launch.Config, weapon.Entity, aim, muzzle, direction, out retreat);

                return reachesTarget || retreat;
            }

            return true;
        }

        public bool CanFire(
            IWeaponHolderBehaviour weapon,
            Transform aim,
            out bool visible,
            bool requireAim = true)
        {
            if (TryGetFiringPosition(weapon, aim, out bool retreat, out visible) == false ||
                retreat)
            {
                return false;
            }

            float2 origin = weapon.MuzzlePoint.WorldPosition;
            float2 forward = weapon.MuzzlePoint.Right;
            Transform self = weapon.Entity.GetBehaviour<Transform>();
            RaycastHit2D hit = Cast(origin, forward, MAX_RANGE, self);
            if (requireAim && (hit.collider == false || hit.collider.transform != aim))
            {
                return false;
            }

            if (hit.collider && hit.collider.TryGetComponent(out IHealthBehaviour health) &&
                health.Entity is IEntityBehaviour other && IsTeammate(weapon.Entity, other))
            {
                return false;
            }

            if (weapon.CurrentWeapon.UseAction is ProjectileLaunchAction launch)
            {
                bool hitsTarget = _projectiles.CheckLaunch(
                    launch.Config, weapon.Entity, aim, origin, forward, out bool unsafeShot);

                return unsafeShot == false && (requireAim == false || hitsTarget);
            }

            return true;
        }

        public RaycastHit2D Cast(
            float2 origin, float2 direction, float distance, Transform ignore)
        {
            Physics2D.Raycast(origin, direction, SolidFilter(), _hits, distance);
            return FindNearest(ignore);
        }

        private static ContactFilter2D SolidFilter()
        {
            return new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = SOLID_LAYERS,
                useTriggers = false
            };
        }

        private RaycastHit2D FindNearest(Transform ignore)
        {
            RaycastHit2D nearest = default;

            foreach (RaycastHit2D hit in _hits)
            {
                if (ignore && hit.collider.transform.IsChildOf(ignore)) continue;
                if (nearest.collider == false || hit.distance < nearest.distance)
                {
                    nearest = hit;
                }
            }

            return nearest;
        }
    }
}
