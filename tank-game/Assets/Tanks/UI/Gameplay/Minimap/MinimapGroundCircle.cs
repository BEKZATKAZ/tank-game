using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.Minimap
{
    public sealed class MinimapGroundCircle
    {
        private const float RADIUS = 55;
        private const int SIDES = 24;

        private readonly List<Rect> _ground = new List<Rect>();
        private readonly Vector2[] _circle = new Vector2[SIDES];
        private readonly Vector2[] _first = new Vector2[SIDES + 4];
        private readonly Vector2[] _second = new Vector2[SIDES + 4];

        public void Draw(
            MeshGenerationContext context,
            MinimapMesh mesh,
            IReadOnlyList<Rect> walls,
            Vector2 arenaSize,
            Vector2 center)
        {
            Rect bounds = Rect.MinMaxRect(
                Mathf.Max(0, center.x - RADIUS), Mathf.Max(0, center.y - RADIUS),
                Mathf.Min(arenaSize.x, center.x + RADIUS),
                Mathf.Min(arenaSize.y, center.y + RADIUS));

            if (bounds.width <= 0 || bounds.height <= 0) return;

            _ground.Clear();
            _ground.Add(bounds);

            foreach (Rect wall in walls)
            {
                Vector2 min = Vector2.Scale(wall.min, arenaSize);
                Vector2 max = Vector2.Scale(wall.max, arenaSize);
                Rect obstacle = Rect.MinMaxRect(min.x, min.y, max.x, max.y);

                if (bounds.Overlaps(obstacle) == false) continue;

                SubtractWall(obstacle);
                if (_ground.Count == 0) return;
            }

            for (int index = 0; index < SIDES; index++)
            {
                float angle = index * (2 * Mathf.PI / SIDES);
                Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                _circle[index] = center + direction * RADIUS;
            }

            int maxVertices = _second.Length;

            mesh.Begin(_ground.Count * maxVertices,
                _ground.Count * (maxVertices - 2) * 3);

            foreach (Rect ground in _ground)
            {
                AddClippedCircle(context, mesh, ground);
            }

            mesh.Draw(context);
        }

        private void SubtractWall(Rect wall)
        {
            for (int index = _ground.Count - 1; index >= 0; index--)
            {
                Rect ground = _ground[index];

                if (ground.Overlaps(wall) == false) continue;

                float left = Mathf.Max(ground.xMin, wall.xMin);
                float right = Mathf.Min(ground.xMax, wall.xMax);
                float top = Mathf.Max(ground.yMin, wall.yMin);
                float bottom = Mathf.Min(ground.yMax, wall.yMax);

                _ground.RemoveAt(index);
                AddGround(ground.xMin, ground.yMin, ground.xMax, top);
                AddGround(ground.xMin, bottom, ground.xMax, ground.yMax);
                AddGround(ground.xMin, top, left, bottom);
                AddGround(right, top, ground.xMax, bottom);
            }
        }

        private void AddGround(float left, float top, float right, float bottom)
        {
            if (left >= right || top >= bottom) return;

            _ground.Add(Rect.MinMaxRect(left, top, right, bottom));
        }

        private void AddClippedCircle(
            MeshGenerationContext context, MinimapMesh mesh, Rect ground)
        {
            int count = Clip(_circle, SIDES, _first, 0, ground.xMin, true);
            count = Clip(_first, count, _second, 0, ground.xMax, false);
            count = Clip(_second, count, _first, 1, ground.yMin, true);
            count = Clip(_first, count, _second, 1, ground.yMax, false);

            if (count < 3) return;
            if (mesh.VertexCount + count > ushort.MaxValue) mesh.Draw(context);

            int firstVertex = mesh.VertexCount;
            Color32 tint = new Color(1, 1, 1, 0.01f);

            for (int index = 0; index < count; index++)
            {
                Vector2 position = _second[index];

                mesh.WriteVertex(position.x, position.y, tint);
            }

            for (int index = 1; index < count - 1; index++)
            {
                mesh.WriteIndex(firstVertex);
                mesh.WriteIndex(firstVertex + index);
                mesh.WriteIndex(firstVertex + index + 1);
            }
        }

        private static int Clip(
            Vector2[] input,
            int count,
            Vector2[] output,
            int axis,
            float edge,
            bool keepGreater)
        {
            if (count == 0) return 0;

            int written = 0;
            Vector2 previous = input[count - 1];
            float direction = keepGreater ? 1 : -1;

            for (int index = 0; index < count; index++)
            {
                Vector2 current = input[index];
                float from = (previous[axis] - edge) * direction;
                float to = (current[axis] - edge) * direction;

                if ((from < 0 && to > 0) || (from > 0 && to < 0))
                {
                    Vector2 intersection = Vector2.LerpUnclamped(previous, current,
                        from / (from - to));

                    intersection[axis] = edge;
                    output[written++] = intersection;
                }

                if (to >= 0) output[written++] = current;

                previous = current;
            }

            return written;
        }
    }
}
