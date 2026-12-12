using System;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI.Navigation
{
    public static class GridPath
    {
        private const int NODE_SIZE = NavigationGridService.NODE_SIZE;
        private const int NO_PARENT = -1;

        public static PathResult Write(
            int node,
            int width,
            float2 origin,
            int[] parents,
            Span<float2> waypoints,
            bool allowPartial,
            bool reachedDestination = true)
        {
            int row = node / width;
            float2 cell = new float2(node - row * width, row);
            float2 endpoint = Center(origin, cell);
            int count = 0;

            int current = node;

            while (current != NO_PARENT)
            {
                count++;
                current = parents[current];
            }

            int written = math.min(count, waypoints.Length);
            bool hasMoreNodes = written < count;

            if (hasMoreNodes && allowPartial == false)
                Debug.LogWarning("Navigation path exceeded the waypoint buffer.");

            for (int i = count - 1; i >= written; i--) node = parents[node];

            for (int i = written - 1; i >= 0; i--)
            {
                int y = node / width;
                int x = node - y * width;
                waypoints[i] = Center(origin, new float2(x, y));
                node = parents[node];
            }

            return new PathResult(written, hasMoreNodes, endpoint, reachedDestination);
        }

        public static float2 Center(float2 origin, float2 cell)
        {
            return origin + (cell + 0.5f) * NODE_SIZE;
        }

        public static bool IsInside(float2 position, int2 resolution)
        {
            return math.all(position >= 0) && math.all(position < (float2)resolution);
        }
    }
}
