using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.Minimap
{
    public static partial class MinimapGeometry
    {
        private const int PROJECTILE_SIDES = 8;
        private const int MAX_PROJECTILES_PER_MESH = ushort.MaxValue / PROJECTILE_SIDES;
        private const float PROJECTILE_RADIUS = 1.5f;
        private static readonly Vector2[] _projectileOffsets = CreateProjectileOffsets();

        public static void DrawProjectiles(
            MeshGenerationContext context,
            MinimapMesh mesh,
            IReadOnlyList<(Vector2 Position, MinimapAffiliation Affiliation)> projectiles,
            Vector2 size,
            Func<MinimapAffiliation, Color> getMarkerColor)
        {
            const int INDICES_PER_PROJECTILE = (PROJECTILE_SIDES - 2) * 3;

            mesh.Begin(projectiles.Count * PROJECTILE_SIDES,
                projectiles.Count * INDICES_PER_PROJECTILE);

            for (int offset = 0; offset < projectiles.Count;
                offset += MAX_PROJECTILES_PER_MESH)
            {
                int count = Mathf.Min(MAX_PROJECTILES_PER_MESH, projectiles.Count - offset);

                for (int index = 0; index < count; index++)
                {
                    (Vector2 position, MinimapAffiliation affiliation) =
                        projectiles[offset + index];

                    Vector2 center = Vector2.Scale(position, size);
                    Color32 tint = getMarkerColor(affiliation);
                    int firstVertex = index * PROJECTILE_SIDES;

                    foreach (Vector2 point in _projectileOffsets)
                    {
                        mesh.WriteVertex(center.x + point.x, center.y + point.y, tint);
                    }

                    for (int side = 1; side < PROJECTILE_SIDES - 1; side++)
                    {
                        mesh.WriteIndex(firstVertex);
                        mesh.WriteIndex(firstVertex + side);
                        mesh.WriteIndex(firstVertex + side + 1);
                    }
                }

                mesh.Draw(context);
            }
        }

        private static Vector2[] CreateProjectileOffsets()
        {
            Vector2[] offsets = new Vector2[PROJECTILE_SIDES];

            for (int side = 0; side < offsets.Length; side++)
            {
                float angle = 2 * Mathf.PI * side / offsets.Length;
                offsets[side] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) *
                    PROJECTILE_RADIUS;
            }

            return offsets;
        }
    }
}
