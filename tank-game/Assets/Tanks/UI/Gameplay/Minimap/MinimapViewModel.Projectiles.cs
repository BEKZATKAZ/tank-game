using System.Collections.Generic;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons.Projectiles;
using UnityEngine;

namespace Tanks.UI.Gameplay.Minimap
{
    public sealed partial class MinimapViewModel
    {
        public IReadOnlyList<(Vector2 Position, MinimapAffiliation Affiliation)>
            Projectiles => _projectiles;

        private readonly IProjectilePoolService _projectilePool;
        private readonly List<(Vector2, MinimapAffiliation)> _projectiles =
            new List<(Vector2, MinimapAffiliation)>();

        private void UpdateProjectiles(
            TeamId? localTeam,
            bool freeForAll,
            MinimapProjectileVisibility visibility)
        {
            foreach (IProjectileBehaviour projectile in
                _projectilePool.GetActiveProjectiles())
            {
                ITransform transform = projectile.Transform;

                if (transform is not { IsValid: true } ||
                    Map.TryProject((Vector2)transform.WorldPosition,
                        out Vector2 position) == false)
                {
                    continue;
                }

                IEntityBehaviour shooter = projectile.Owner?.Entity;
                MinimapAffiliation affiliation =
                    GetProjectileAffiliation(shooter, localTeam, freeForAll);

                if (visibility == MinimapProjectileVisibility.Allies &&
                    affiliation != MinimapAffiliation.Local &&
                    affiliation != MinimapAffiliation.Teammate)
                {
                    continue;
                }

                _projectiles.Add((position, affiliation));
            }
        }

        private static MinimapAffiliation GetProjectileAffiliation(
            IEntityBehaviour shooter, TeamId? localTeam, bool freeForAll)
        {
            if (shooter is not { IsValid: true }) return MinimapAffiliation.Unknown;
            if (shooter.IsLocalPlayer) return MinimapAffiliation.Local;

            return GetAffiliation(localTeam, GetTeam(shooter), freeForAll);
        }

        private static MinimapAffiliation GetAffiliation(
            TeamId? localTeam, TeamId? shooterTeam, bool freeForAll)
        {
            if (freeForAll) return MinimapAffiliation.Enemy;

            if (localTeam.HasValue == false || shooterTeam.HasValue == false)
                return MinimapAffiliation.Unknown;

            return localTeam == shooterTeam
                ? MinimapAffiliation.Teammate
                : MinimapAffiliation.Enemy;
        }
    }
}
