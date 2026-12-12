using Tanks.Shared.Generation;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Items.Behaviours.Active
{
    public sealed partial class MimicBehaviour
    {
        private readonly Collider2D[] _spawnOverlaps = new Collider2D[1];

        private float2 GetSpawnPosition()
        {
            float2 ownerPosition = Owner.Transform.WorldPosition;

            if (_tilemap.Current is not TilemapGenerated map ||
                Prefab.TryGetComponent(out BoxCollider2D hull) == false)
            {
                return ownerPosition;
            }

            Vector2 boundsMin = map.Bounds.min;
            Vector2 boundsMax = map.Bounds.max;
            Vector2 scale = hull.transform.lossyScale;
            Vector2 offset = Vector2.Scale(hull.offset, scale);
            Vector2 size = hull.size + Vector2.one * (hull.edgeRadius * 2);
            Vector2 halfSize = Vector2.Scale(size, (Vector2)math.abs((float2)scale));
            halfSize *= 0.5f;

            bool isMaze = math.all(map.Resolution > 0);
            float step = isMaze ? map.Settings.WallWidth * 2 : 1;
            float inset = isMaze ? map.Settings.WallWidth * 1.5f : 0.5f;

            int2 resolution = isMaze
                ? map.Resolution
                : (int2)math.floor((float2)(boundsMax - boundsMin));

            float2 bestPosition = ownerPosition;
            float bestDistance = -1;

            ContactFilter2D filter = new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = (1 << 0) | (1 << 3) | (1 << 6),
                useTriggers = false
            };

            Physics2D.SyncTransforms();

            for (int y = 0; y < resolution.y; y++)
            {
                for (int x = 0; x < resolution.x; x++)
                {
                    float2 cell = new float2(x, y);
                    float2 candidate = (float2)boundsMin + inset + cell * step;
                    float distance = math.lengthsq(candidate - ownerPosition);

                    if (distance <= bestDistance) continue;
                    Vector2 center = (Vector2)candidate + offset;

                    if (math.any((float2)(center - halfSize) < (float2)boundsMin) ||
                        math.any((float2)(center + halfSize) > (float2)boundsMax))
                    {
                        continue;
                    }

                    if (Physics2D.OverlapBox(center, halfSize * 2, 0, filter, _spawnOverlaps) > 0)
                    {
                        continue;
                    }

                    bestPosition = candidate;
                    bestDistance = distance;
                }
            }

            return bestPosition;
        }
    }
}
