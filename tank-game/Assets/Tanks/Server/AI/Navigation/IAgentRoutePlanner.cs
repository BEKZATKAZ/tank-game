using System;
using Unity.Mathematics;

namespace Tanks.Server.AI.Navigation
{
    public interface IAgentRoutePlanner
    {
        PathResult Build(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool exact,
            bool stalled);

        bool IsValid(float2 from, ReadOnlySpan<float2> waypoints, float2? endpoint);
    }
}
