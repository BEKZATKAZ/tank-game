using System;
using Tanks.Server.AI.Navigation;
using Unity.Mathematics;

namespace Tanks.Server.AI
{
    public interface IBotDangerZoneService
    {
        bool IsPositionSafe(float2 position, float footprint);
        bool IsRouteSafe(float2 from, ReadOnlySpan<float2> waypoints, float footprint);

        PathResult TryBuildSafeRoute(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            float footprint,
            bool exact = false,
            bool stalled = false);

        PathResult TryBuildEscapeRoute(float2 from, Span<float2> waypoints, float footprint);
    }
}
