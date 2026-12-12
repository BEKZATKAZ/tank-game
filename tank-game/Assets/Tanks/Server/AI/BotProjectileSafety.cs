using System.Collections.Generic;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Weapons.Data.Actions;
using Tanks.Shared.Weapons.Projectiles;
using Tanks.Shared.Weapons.Projectiles.Modules;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI
{
    public sealed class BotProjectileSafety
    {
        public BotProjectileSafety(BotCombat combat)
        {
            _combat = combat;
        }

        private readonly BotCombat _combat;
        private const float BLAST_MARGIN = 0.25f;
        private const int MAX_CHAIN_DEPTH = 4;
        private readonly List<Collider2D> _overlaps = new List<Collider2D>();
        private readonly Dictionary<ProjectileBehaviour, RadialDamageModule[]> _radial =
            new Dictionary<ProjectileBehaviour, RadialDamageModule[]>();
        private readonly Dictionary<ProjectileBehaviour, WeaponActionModule[]> _children =
            new Dictionary<ProjectileBehaviour, WeaponActionModule[]>();

        public float GetBlastRadius(ProjectileLaunchActionConfig config)
        {
            if (_radial.TryGetValue(config.Prefab, out RadialDamageModule[] modules) ==
                false)
            {
                modules = config.Prefab.GetComponentsInChildren<RadialDamageModule>(true);
                _radial.Add(config.Prefab, modules);
            }

            float radius = 0;
            foreach (RadialDamageModule module in modules)
            {
                radius = math.max(radius, module.Radius);
            }

            return radius;
        }

        public bool IsBlastSafe(IEntityBehaviour owner, float2 center, float radius)
        {
            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = 1 << 3,
                useTriggers = false
            };

            Physics2D.OverlapCircle(center, radius + BLAST_MARGIN, filter, _overlaps);
            foreach (Collider2D collider in _overlaps)
            {
                if (collider.TryGetComponent(out IHealthBehaviour health) &&
                    (health.Entity == owner || BotCombat.IsTeammate(owner, health.Entity)))
                {
                    return false;
                }
            }

            return true;
        }

        public bool CheckLaunch(
            ProjectileLaunchActionConfig config,
            IEntityBehaviour owner,
            Transform aim,
            float2 origin,
            float2 forward,
            out bool unsafeSplash,
            int depth = 0)
        {
            unsafeSplash = false;
            if (depth >= MAX_CHAIN_DEPTH)
            {
                unsafeSplash = true;
                return false;
            }

            float splash = GetBlastRadius(config);
            if (IsBlastSafe(owner, origin, config.Prefab.Radius) == false)
            {
                unsafeSplash = true;
                return false;
            }

            if (_children.TryGetValue(config.Prefab, out WeaponActionModule[] children) ==
                false)
            {
                children = config.Prefab.GetComponentsInChildren<WeaponActionModule>(true);
                _children.Add(config.Prefab, children);
            }

            bool reachesTarget = false;
            for (int index = 1; index <= config.ProjectileCount; index++)
            {
                float angle = math.radians(config.GetSpreadOffset(index));
                math.sincos(angle, out float sin, out float cos);
                float2 direction = new float2(
                    forward.x * cos - forward.y * sin,
                    forward.x * sin + forward.y * cos);
                float2 point = origin;
                float remaining = config.Prefab.Speed * config.Prefab.LifeTime;
                ProjectileModuleCallbackFlags events =
                    ProjectileModuleCallbackFlags.ProjectileDone;

                for (int bounce = 0; remaining > 0; bounce++)
                {
                    RaycastHit2D hit = _combat.Cast(point, direction, remaining, null);
                    if (hit.collider == false)
                    {
                        point += direction * remaining;
                        break;
                    }

                    if (hit.collider.TryGetComponent(out IHealthBehaviour health))
                    {
                        if (health.Entity == owner || BotCombat.IsTeammate(owner, health.Entity))
                        {
                            unsafeSplash = true;
                            return false;
                        }

                        point = hit.point;
                        reachesTarget |= hit.collider.transform == aim;
                        events |= ProjectileModuleCallbackFlags.HitEntity;
                        break;
                    }

                    float travel = math.max(0, hit.distance - config.Prefab.Radius);
                    point += direction * travel + (float2)hit.normal * 0.001f;
                    direction = math.reflect(direction, hit.normal);
                    remaining -= travel;
                    events |= ProjectileModuleCallbackFlags.HitWall;

                    if (bounce >= config.Prefab.MaxRicochetCount) break;
                }

                if (splash > 0)
                {
                    if (IsBlastSafe(owner, point, splash) == false)
                    {
                        unsafeSplash = true;
                        return false;
                    }

                    if (aim.TryGetComponent(out Collider2D collider))
                    {
                        float2 closest = collider.ClosestPoint(point);
                        float2 delta = closest - point;
                        float distance = math.length(delta);

                        reachesTarget |= distance <= splash &&
                            Physics2D.Raycast(point, math.normalizesafe(delta),
                                distance, 1).collider == false;
                    }
                }

                foreach (WeaponActionModule child in children)
                {
                    if ((child.LaunchOn & events) == 0) continue;
                    if (child.Config is not ProjectileLaunchActionConfig next)
                    {
                        unsafeSplash = true;
                        return false;
                    }

                    bool reaches = CheckLaunch(next, owner, aim, point, direction,
                        out bool unsafeChild, depth + 1);
                    if (unsafeChild)
                    {
                        unsafeSplash = true;
                        return false;
                    }

                    reachesTarget |= reaches;
                }
            }

            return reachesTarget;
        }
    }
}
