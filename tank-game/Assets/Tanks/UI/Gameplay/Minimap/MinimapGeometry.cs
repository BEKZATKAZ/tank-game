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

        public static void DrawPickup(Painter2D painter, Vector2 position, Color color)
        {
            const float HALF_DIAGONAL = 4;

            Vector2 horizontal = Vector2.right * HALF_DIAGONAL;
            Vector2 vertical = Vector2.up * HALF_DIAGONAL;

            painter.fillColor = color;
            painter.BeginPath();
            painter.MoveTo(position - vertical);
            painter.LineTo(position + horizontal);
            painter.LineTo(position + vertical);
            painter.LineTo(position - horizontal);
            painter.ClosePath();
            painter.Fill();
        }

        public static void DrawWalls(
            MeshGenerationContext context, IReadOnlyList<Rect> walls, Vector2 size)
        {
            for (int offset = 0; offset < walls.Count; offset += MAX_WALLS_PER_MESH)
            {
                int count = Mathf.Min(MAX_WALLS_PER_MESH, walls.Count - offset);
                MeshWriteData mesh = context.Allocate(count * 4, count * 6);

                for (int index = 0; index < count; index++)
                {
                    Rect wall = walls[offset + index];
                    Vector2 min = Vector2.Scale(wall.min, size);
                    Vector2 max = Vector2.Scale(wall.max, size);
                    int vertex = index * 4;

                    WriteCorners(mesh, min, max, _wallColor);
                    WriteQuad(mesh, vertex, vertex + 1, vertex + 2, vertex + 3);
                }
            }
        }

        public static void DrawVignette(MeshGenerationContext context, Vector2 size)
        {
            if (size.x <= 0 || size.y <= 0) return;

            MeshWriteData mesh = context.Allocate((VIGNETTE_STEPS + 1) * 4,
                VIGNETTE_STEPS * 4 * 6);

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
        }

        private static void WriteCorners(
            MeshWriteData mesh, Vector2 min, Vector2 max, Color32 tint)
        {
            WriteVertex(mesh, min.x, min.y, tint);
            WriteVertex(mesh, max.x, min.y, tint);
            WriteVertex(mesh, max.x, max.y, tint);
            WriteVertex(mesh, min.x, max.y, tint);
        }

        private static void WriteVertex(MeshWriteData mesh, float x, float y, Color32 tint)
        {
            mesh.SetNextVertex(new Vertex
            {
                position = new Vector3(x, y, Vertex.nearZ),
                tint = tint
            });
        }

        private static void WriteQuad(MeshWriteData mesh, int a, int b, int c, int d)
        {
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)b);
            mesh.SetNextIndex((ushort)c);
            mesh.SetNextIndex((ushort)a);
            mesh.SetNextIndex((ushort)c);
            mesh.SetNextIndex((ushort)d);
        }
    }
}
