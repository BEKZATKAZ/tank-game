using System;
using Tanks.Server.AI.Navigation;
using Tanks.Shared.Entities;
using Unity.Mathematics;

namespace Tanks.Server.AI
{
    public sealed class BotRoutePolicy : IAgentRoutePlanner
    {
        public BotRoutePolicy(
            IBotDangerZoneService dangerZone, EntityBehaviour entity, bool escape)
        {
            _dangerZone = dangerZone;
            _entity = entity;
            _escape = escape;
        }

        private readonly IBotDangerZoneService _dangerZone;
        private readonly EntityBehaviour _entity;
        private readonly bool _escape;

        public float Footprint => math.length(_entity.Size * 0.5f);

        public bool AllowsPosition(float2 position)
        {
            return _dangerZone.IsPositionSafe(position, Footprint);
        }

        public PathResult Build(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool exact,
            bool stalled)
        {
            return _escape
                ? _dangerZone.TryBuildEscapeRoute(from, waypoints, Footprint)
                : _dangerZone.TryBuildSafeRoute(
                    from, destination, waypoints, Footprint, exact, stalled);
        }

        public bool IsValid(
            float2 from, ReadOnlySpan<float2> waypoints, float2? endpoint)
        {
            if (_escape)
            {
                return _dangerZone.IsPositionSafe(from, Footprint) == false &&
                    endpoint is float2 goal && _dangerZone.IsPositionSafe(goal, Footprint);
            }

            return _dangerZone.IsRouteSafe(from, waypoints, Footprint) &&
                (endpoint is not float2 target ||
                 _dangerZone.IsPositionSafe(target, Footprint));
        }
    }
}
