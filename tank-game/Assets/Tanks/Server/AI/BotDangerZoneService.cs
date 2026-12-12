using System;
using Tanks.Server.AI.Navigation;
using Tanks.Server.GameModes;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI
{
    public sealed class BotDangerZoneService : IBotDangerZoneService
    {
        public BotDangerZoneService(
            DangerZoneBounds bounds, AgentRoutePlanner planner, IPathfindingService paths)
        {
            _bounds = bounds;
            _planner = planner;
            _paths = paths;
        }

        private readonly DangerZoneBounds _bounds;
        private readonly AgentRoutePlanner _planner;
        private readonly IPathfindingService _paths;

        public bool IsPositionSafe(float2 position, float footprint)
        {
            return GetArea(footprint) is not Rect area || area.Contains(position);
        }

        public bool IsRouteSafe(
            float2 from, ReadOnlySpan<float2> waypoints, float footprint)
        {
            if (GetArea(footprint) is not Rect area) return true;
            if (area.Contains(from) == false) return false;

            foreach (float2 point in waypoints)
            {
                if (area.Contains(point) == false) return false;
            }

            return true;
        }

        public PathResult TryBuildSafeRoute(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            float footprint,
            bool exact = false,
            bool stalled = false)
        {
            return _planner.Build(
                from, destination, waypoints, exact, stalled, GetArea(footprint));
        }

        public PathResult TryBuildEscapeRoute(
            float2 from, Span<float2> waypoints, float footprint)
        {
            if (GetArea(footprint) is not Rect area || area.Contains(from) ||
                area.width <= 0 || area.height <= 0 || waypoints.Length == 0)
            {
                return default;
            }

            PathResult escape = _paths.FindNearestInArea(from, area, waypoints, footprint);

            // A tank can fit through a gap narrower than its turning circle.
            return escape.NodeCount > 0 || footprint <= 0
                ? escape
                : _paths.FindNearestInArea(from, area, waypoints);
        }

        private Rect? GetArea(float footprint)
        {
            if (_bounds.SafeArea is not Rect area) return null;

            // Keep room for the full tank as the body turns.
            float inset = math.max(0, footprint);
            return new Rect(
                area.xMin + inset, area.yMin + inset,
                math.max(0, area.width - 2 * inset),
                math.max(0, area.height - 2 * inset));
        }
    }
}
