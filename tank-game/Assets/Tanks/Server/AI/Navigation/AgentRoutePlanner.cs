using System;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI.Navigation
{
    public sealed class AgentRoutePlanner : IAgentRoutePlanner
    {
        public AgentRoutePlanner(IPathfindingService pathfinding)
        {
            _pathfinding = pathfinding;
        }

        public const int WaypointCapacity = 32;
        private readonly IPathfindingService _pathfinding;

        public bool IsValid(
            float2 from, ReadOnlySpan<float2> waypoints, float2? endpoint)
        {
            return true;
        }

        public PathResult Build(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool exact,
            bool stalled)
        {
            return Build(from, destination, waypoints, exact, stalled, null);
        }

        public PathResult Build(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool exact,
            bool stalled,
            Rect? allowed)
        {
            if (waypoints.Length == 0 ||
                (allowed is Rect bounds &&
                 (bounds.Contains(from) == false || bounds.Contains(destination) == false)))
            {
                return default;
            }

            int capacity = math.min(waypoints.Length, WaypointCapacity);
            PathResult result = _pathfinding.BuildPath(
                from, destination, waypoints.Slice(0, capacity), true, allowed);

            bool endpointOutside = allowed is Rect area && result.Endpoint is float2 cell &&
                area.Contains(cell) == false;
            if ((exact || endpointOutside || result.NodeCount == 0) &&
                IsClear(from, destination))
            {
                waypoints[0] = destination;
                return new PathResult(1, endpoint: destination);
            }

            if (result.NodeCount == 0 || (allowed.HasValue && result.ReachedDestination == false))
            {
                return default;
            }

            int count = result.NodeCount;
            if (exact && result.HasMoreNodes == false && count < waypoints.Length &&
                IsClear(waypoints[count - 1], destination))
            {
                waypoints[count++] = destination;
                result = new PathResult(count, endpoint: destination);
            }

            if (exact == false && (result.HasMoreNodes || stalled) &&
                result.Endpoint is float2 end && IsClear(from, end))
            {
                waypoints[0] = end;
                return new PathResult(
                    1, endpoint: end, reachedDestination: result.ReachedDestination);
            }

            count = Simplify(from, waypoints.Slice(0, count));
            return new PathResult(
                count, result.HasMoreNodes, result.Endpoint, result.ReachedDestination);
        }

        public static bool IsClear(float2 from, float2 to)
        {
            float2 delta = to - from;
            float distance = math.length(delta);
            if (distance == 0) return true;

            Vector2 size = Vector2.one * (NavigationGridService.NODE_SIZE * 0.99f);
            RaycastHit2D hit = Physics2D.BoxCast(
                from, size, 0, delta / distance, distance, layerMask: 1);

            return hit.collider == null;
        }

        private static int Simplify(float2 position, Span<float2> route)
        {
            if (route.Length < 2) return route.Length;

            route[0] = position;
            int written = 1;
            int anchor = 0;
            while (anchor < route.Length - 1)
            {
                int next = anchor + 1;
                int last = route.Length - 1;
                if (next < last && IsClear(position, route[last])) next = last;
                while (next + 1 < route.Length && IsClear(position, route[next + 1]))
                {
                    next++;
                }

                position = route[next];
                route[written++] = position;
                anchor = next;
            }

            return written;
        }
    }
}
