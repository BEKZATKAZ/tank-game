using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.Minimap
{
    public static partial class MinimapGeometry
    {
        private const int MAX_WALLS_PER_MESH = ushort.MaxValue / 4;
        private const int VIGNETTE_STEPS = 16;
        private const float EDGE_OPACITY = 0.45f;
        private const float CLEAR_FRACTION = 0.35f;

        private static readonly Color32 _wallColor = new Color32(64, 64, 64, 204);

        public static void DrawPickups(
            MeshGenerationContext context,
            MinimapMesh mesh,
            IReadOnlyList<(Vector2 Position, Color AccentColor)> pickups,
            Vector2 size)
        {
            const float HALF_DIAGONAL = 4;
            const int MAX_PICKUPS_PER_MESH = ushort.MaxValue / 4;

            mesh.Begin(pickups.Count * 4, pickups.Count * 6);

            for (int offset = 0; offset < pickups.Count; offset += MAX_PICKUPS_PER_MESH)
            {
                int count = Mathf.Min(MAX_PICKUPS_PER_MESH, pickups.Count - offset);

                for (int index = 0; index < count; index++)
                {
                    (Vector2 position, Color color) = pickups[offset + index];
                    Vector2 center = Vector2.Scale(position, size);
                    Color32 tint = color;
                    int vertex = index * 4;

                    mesh.WriteVertex(center.x, center.y - HALF_DIAGONAL, tint);
                    mesh.WriteVertex(center.x + HALF_DIAGONAL, center.y, tint);
                    mesh.WriteVertex(center.x, center.y + HALF_DIAGONAL, tint);
                    mesh.WriteVertex(center.x - HALF_DIAGONAL, center.y, tint);
                    WriteQuad(mesh, vertex, vertex + 1, vertex + 2, vertex + 3);
                }

                mesh.Draw(context);
            }
        }

        public static void DrawWalls(
            MeshGenerationContext context,
            MinimapMesh mesh,
            IReadOnlyList<Rect> walls,
            Vector2 size)
        {
            mesh.Begin(walls.Count * 4, walls.Count * 6);

            for (int offset = 0; offset < walls.Count; offset += MAX_WALLS_PER_MESH)
            {
                int count = Mathf.Min(MAX_WALLS_PER_MESH, walls.Count - offset);
                for (int index = 0; index < count; index++)
                {
                    Rect wall = walls[offset + index];
                    Vector2 min = Vector2.Scale(wall.min, size);
                    Vector2 max = Vector2.Scale(wall.max, size);
                    int vertex = index * 4;

                    WriteCorners(mesh, min, max, _wallColor);
                    WriteQuad(mesh, vertex, vertex + 1, vertex + 2, vertex + 3);
                }

                mesh.Draw(context);
            }
        }

        public static void DrawVignette(
            MeshGenerationContext context, MinimapMesh mesh, Vector2 size)
        {
            if (size.x <= 0 || size.y <= 0) return;

            mesh.Begin((VIGNETTE_STEPS + 1) * 4, VIGNETTE_STEPS * 4 * 6);

            for (int step = 0; step <= VIGNETTE_STEPS; step++)
            {
                float progress = (float)step / VIGNETTE_STEPS;
                float inset = Mathf.Lerp(0, (1 - CLEAR_FRACTION) * 0.5f, progress);
                float opacity = Mathf.SmoothStep(EDGE_OPACITY, 0, progress);
                Color32 tint = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(255 * opacity));

                WriteCorners(mesh, size * inset, size * (1 - inset), tint);
            }

            for (int step = 0; step < VIGNETTE_STEPS; step++)
            {
                int outer = step * 4;
                int inner = outer + 4;

                for (int side = 0; side < 4; side++)
                {
                    int next = (side + 1) % 4;

                    WriteQuad(mesh, outer + side, outer + next,
                        inner + next, inner + side);
                }
            }

            mesh.Draw(context);
        }

        private static void WriteCorners(
            MinimapMesh mesh, Vector2 min, Vector2 max, Color32 tint)
        {
            mesh.WriteVertex(min.x, min.y, tint);
            mesh.WriteVertex(max.x, min.y, tint);
            mesh.WriteVertex(max.x, max.y, tint);
            mesh.WriteVertex(min.x, max.y, tint);
        }

        private static void WriteQuad(MinimapMesh mesh, int a, int b, int c, int d)
        {
            mesh.WriteIndex(a);
            mesh.WriteIndex(b);
            mesh.WriteIndex(c);
            mesh.WriteIndex(a);
            mesh.WriteIndex(c);
            mesh.WriteIndex(d);
        }
    }
}
