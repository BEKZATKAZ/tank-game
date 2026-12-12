using System;
using Tanks.Server.AI.Navigation;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Tests.Navigation
{
    internal sealed class NavMeshTestPathfinder : IPathfindingService
    {
        public float2[] Route = Array.Empty<float2>();
        public bool HasMoreNodes;
        public bool ReachedDestination = true;
        public float2? Endpoint;
        public int Calls;
        public float2 From;
        public float2 Destination;

        public PathResult FindNearestInArea(
            float2 from, Rect area, Span<float2> waypoints, float clearance = 0)
        {
            return BuildPath(from, area.center, waypoints);
        }

        public PathResult BuildPath(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool allowPartial = false,
            Rect? allowed = null)
        {
            Calls++;
            From = from;
            Destination = destination;

            Route.AsSpan().CopyTo(waypoints);
            return new PathResult(
                Route.Length, HasMoreNodes, Endpoint, ReachedDestination);
        }
    }
}
