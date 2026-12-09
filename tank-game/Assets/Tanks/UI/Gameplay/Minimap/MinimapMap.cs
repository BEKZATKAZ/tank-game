using System.Collections.Generic;
using Tanks.Shared.Generation;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tanks.UI.Gameplay.Minimap
{
    public sealed class MinimapMap
    {
        private MinimapMap(Rect worldBounds)
        {
            _worldBounds = worldBounds;
        }

        public IReadOnlyList<Rect> Walls => _walls;

        private readonly Rect _worldBounds;
        private readonly List<Rect> _walls = new List<Rect>();

        public static MinimapMap FromTilemap(TilemapGenerated message)
        {
            Bounds bounds = message.Bounds;
            Tilemap tilemap = message.WallTilemap;

            if (tilemap == false || bounds.size.x <= 0 || bounds.size.y <= 0)
                return null;

            Rect worldBounds = Rect.MinMaxRect(
                bounds.min.x, bounds.min.y, bounds.max.x, bounds.max.y);

            MinimapMap map = new MinimapMap(worldBounds);

            map.ReadWalls(tilemap);

            return map;
        }

        public Rect Fit(Rect panel)
        {
            float scale = Mathf.Min(panel.width / _worldBounds.width,
                panel.height / _worldBounds.height);

            Vector2 size = _worldBounds.size * scale;
            return new Rect(panel.center - size * 0.5f, size);
        }

        public bool TryProject(Vector2 worldPosition, out Vector2 position)
        {
            position = Project(worldPosition);
            return position.x >= 0 && position.x <= 1 &&
                position.y >= 0 && position.y <= 1;
        }

        public Rect FitSafeArea(Rect worldRect)
        {
            float widthScale = worldRect.width / _worldBounds.width;
            float heightScale = worldRect.height / _worldBounds.height;

            // Start tinting when both axes reach the arena.
            float scale = Mathf.Clamp01(Mathf.Max(widthScale, heightScale));
            float inset = (1 - scale) * 0.5f;

            return new Rect(inset, inset, scale, scale);
        }

        private Vector2 Project(Vector2 position)
        {
            return new Vector2(
                (position.x - _worldBounds.xMin) / _worldBounds.width,
                (_worldBounds.yMax - position.y) / _worldBounds.height);
        }

        private void ReadWalls(Tilemap tilemap)
        {
            BoundsInt cells = tilemap.cellBounds;
            TileBase[] tiles = tilemap.GetTilesBlock(cells);
            int index = 0;

            for (int z = cells.zMin; z < cells.zMax; z++)
            {
                for (int y = cells.yMin; y < cells.yMax; y++)
                {
                    int start = cells.xMin;

                    for (int x = cells.xMin; x < cells.xMax; x++, index++)
                    {
                        if (tiles[index]) continue;

                        AddWall(tilemap, start, x, y, z);
                        start = x + 1;
                    }

                    AddWall(tilemap, start, cells.xMax, y, z);
                }
            }
        }

        private void AddWall(Tilemap tilemap, int start, int end, int y, int z)
        {
            if (start == end) return;

            Vector3Int startCell = new Vector3Int(start, y, z);
            Vector3Int endCell = new Vector3Int(end, y + 1, z);
            Vector2 lower = Project(tilemap.CellToWorld(startCell));
            Vector2 upper = Project(tilemap.CellToWorld(endCell));

            Rect wall = Rect.MinMaxRect(
                Mathf.Clamp01(lower.x), Mathf.Clamp01(upper.y),
                Mathf.Clamp01(upper.x), Mathf.Clamp01(lower.y));

            if (wall.width > 0 && wall.height > 0) _walls.Add(wall);
        }
    }
}
