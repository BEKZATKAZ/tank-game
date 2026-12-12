using System;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI.Navigation
{
    public interface IPathfindingService
    {
        PathResult BuildPath(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool allowPartial = false,
            Rect? allowed = null);

        PathResult FindNearestInArea(
            float2 from, Rect area, Span<float2> waypoints, float clearance = 0);
    }
}
