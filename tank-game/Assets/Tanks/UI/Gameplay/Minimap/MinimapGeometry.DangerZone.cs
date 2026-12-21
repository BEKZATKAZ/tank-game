using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.Minimap
{
    public static partial class MinimapGeometry
    {
        private static readonly Color32 _dangerFill = new Color32(11, 255, 59, 31);
        private static readonly Color32 _dangerEdge = new Color32(255, 255, 255, 255);

        internal static void DrawDangerZone(
            MeshGenerationContext context,
            MinimapMesh mesh,
            Rect safeArea,
            Vector2 size)
        {
            if (size.x <= 0 || size.y <= 0) return;

            Vector2 min = Vector2.Scale(safeArea.min, size);
            Vector2 max = Vector2.Scale(safeArea.max, size);

            float left = Mathf.Clamp(min.x, 0, size.x);
            float top = Mathf.Clamp(min.y, 0, size.y);
            float right = Mathf.Clamp(max.x, 0, size.x);
            float bottom = Mathf.Clamp(max.y, 0, size.y);

            mesh.Begin(16, 24);

            if (left >= right || top >= bottom)
            {
                AddDangerFill(mesh, 0, 0, size.x, size.y);
                mesh.Draw(context);
                return;
            }

            if (left == 0 && top == 0 && right == size.x && bottom == size.y) return;

            AddDangerFill(mesh, 0, 0, size.x, top);
            AddDangerFill(mesh, 0, bottom, size.x, size.y);
            AddDangerFill(mesh, 0, top, left, bottom);
            AddDangerFill(mesh, right, top, size.x, bottom);
            mesh.Draw(context);

            Painter2D painter = context.painter2D;

            painter.strokeColor = _dangerEdge;
            painter.lineWidth = 1.5f;
            painter.BeginPath();

            if (min.y >= 0) AddEdge(painter, left, top, right, top);
            if (max.x <= size.x) AddEdge(painter, right, top, right, bottom);
            if (max.y <= size.y) AddEdge(painter, right, bottom, left, bottom);

            if (min.x >= 0) AddEdge(painter, left, bottom, left, top);
            if (min.y >= 0 || max.x <= size.x || max.y <= size.y || min.x >= 0)painter.Stroke();
        }

        private static void AddDangerFill(
            MinimapMesh mesh,
            float left,
            float top,
            float right,
            float bottom)
        {
            if (left >= right || top >= bottom) return;

            int vertex = mesh.VertexCount;
            Vector2 min = new Vector2(left, top);
            Vector2 max = new Vector2(right, bottom);

            WriteCorners(mesh, min, max, _dangerFill);
            WriteQuad(mesh, vertex, vertex + 1, vertex + 2, vertex + 3);
        }

        private static void AddEdge(
            Painter2D painter, float left, float top, float right, float bottom)
        {
            painter.MoveTo(new Vector2(left, top));
            painter.LineTo(new Vector2(right, bottom));
        }
    }
}
