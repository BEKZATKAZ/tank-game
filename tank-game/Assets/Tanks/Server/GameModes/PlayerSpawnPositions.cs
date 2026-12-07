using System;
using System.Collections.Generic;
using Tanks.Core.Lobbies.Sessions;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;
using Random = Unity.Mathematics.Random;

namespace Tanks.Server.GameModes
{
    public sealed class PlayerSpawnPositions : IDisposable
    {
        public PlayerSpawnPositions(MapGenerationSettings map, uint seed)
        {
            _random = Random.CreateFromIndex(seed);
            _candidates = CreateCandidates(map);
        }

        private const float PLAYER_SPAWN_RADIUS = 2;

        private readonly Random _random;
        private NativeList<float2> _candidates;

        public bool TryTakeFarthest(List<float2> used, out float2 position)
        {
            // Restart from the round seed to preserve Deathmatch tie-breaking.
            Random random = _random;
            int bestIndex = -1;
            float bestDistance = float.MinValue;

            for (int i = 0; i < _candidates.Length; i++)
            {
                float2 candidate = _candidates[i];
                if (IsBlocked(candidate)) continue;

                float nearestDistance = used.Count == 0 ? 0 : float.MaxValue;

                foreach (float2 usedPosition in used)
                {
                    float distance = math.lengthsq(candidate - usedPosition);
                    nearestDistance = math.min(nearestDistance, distance);
                }

                bool tied = math.abs(nearestDistance - bestDistance) < 0.001f;
                if (nearestDistance > bestDistance || (tied && random.NextBool()))
                {
                    bestIndex = i;
                    bestDistance = nearestDistance;
                }
            }

            return TryTake(bestIndex, out position);
        }

        public bool TryTakeNearest(float2 anchor, out float2 position)
        {
            int bestIndex = -1;
            float bestDistance = float.MaxValue;

            for (int i = 0; i < _candidates.Length; i++)
            {
                float2 candidate = _candidates[i];
                float distance = math.lengthsq(candidate - anchor);
                if (distance >= bestDistance || IsBlocked(candidate)) continue;

                bestIndex = i;
                bestDistance = distance;
            }

            return TryTake(bestIndex, out position);
        }

        public void Dispose()
        {
            _candidates.Dispose();
        }

        private bool TryTake(int index, out float2 position)
        {
            position = default;
            if (index < 0) return false;

            position = _candidates[index];
            _candidates.RemoveAt(index);
            return true;
        }

        private static bool IsBlocked(float2 candidate)
        {
            return Physics2D.OverlapCircle(candidate, PLAYER_SPAWN_RADIUS) != null;
        }

        private static NativeList<float2> CreateCandidates(MapGenerationSettings map)
        {
            Vector2Int resolution = map.Resolution;
            NativeList<float2> candidates = new NativeList<float2>(
                resolution.x * resolution.y, Allocator.Temp);

            float step = map.WallWidth * 2;
            float left = map.WallWidth * 1.5f;
            float right = (resolution.x * step) - left;
            float bottom = left;
            float top = (resolution.y * step) - bottom;

            for (int x = 0; x < resolution.x; x++)
            {
                float worldX = left + x * step;
                candidates.Add(new float2(worldX, bottom));
                if (resolution.y > 1) candidates.Add(new float2(worldX, top));
            }

            for (int y = 1; y < resolution.y - 1; y++)
            {
                float worldY = bottom + y * step;
                candidates.Add(new float2(left, worldY));
                if (resolution.x > 1) candidates.Add(new float2(right, worldY));
            }

            for (int y = 1; y < resolution.y - 1; y++)
            {
                for (int x = 1; x < resolution.x - 1; x++)
                {
                    candidates.Add(new float2(left + x * step, bottom + y * step));
                }
            }

            return candidates;
        }
    }
}
