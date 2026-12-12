using System;
using Tanks.Shared.Input;
using Unity.Mathematics;

namespace Tanks.Server.AI.Navigation
{
    internal sealed class NavMeshMotion
    {
        public NavMeshMotion(int capacity)
        {
            _segments = new NavMeshSegment[capacity * 2 - 1];
        }

        private const int CELL_SIZE = NavigationGridService.NODE_SIZE;
        private const float CORNER_RADIUS = CELL_SIZE * 0.25f;
        private const float LOOKAHEAD = CELL_SIZE * 0.125f;
        private const float TRACK_TOLERANCE = CELL_SIZE * 0.025f;
        private const float ARRIVAL_RADIUS = CELL_SIZE * 0.0625f;
        private const float MIN_FORWARD_ALIGNMENT = 0.70710678f;
        private const float CORNER_THROTTLE = 0.2f;

        private readonly NavMeshSegment[] _segments;

        private int _count;
        private int _index;
        private float _remaining;

        public bool HasRoute => _index < _count;
        public int MaximumRoutePoints => _segments.Length * 2;

        public int CopyRemainingRoutePoints(Span<float2> points)
        {
            int count = 0;
            for (int index = _index; index < _count; index++)
            {
                NavMeshSegment segment = _segments[index];
                if (segment.IsCurved) points[count++] = segment.Control;
                points[count++] = segment.End;
            }

            return count;
        }

        public void SetPath(float2 position, ReadOnlySpan<float2> nodes)
        {
            _count = 0;
            _index = 0;
            _remaining = 0;

            float2 cursor = position;

            // The first node is the center of the cell the agent already occupies.
            for (int i = 1; i < nodes.Length - 1; i++)
            {
                float2 corner = nodes[i];
                float2 incoming = corner - nodes[i - 1];
                float2 outgoing = nodes[i + 1] - corner;
                float cross = incoming.x * outgoing.y - incoming.y * outgoing.x;

                if (cross == 0 && math.dot(incoming, outgoing) >= 0) continue;

                float inLength = math.length(incoming);
                float outLength = math.length(outgoing);
                float radius = math.min(inLength, outLength) * 0.5f;
                radius = math.min(CORNER_RADIUS, radius);
                float2 entry = corner - incoming * (radius / inLength);
                float2 exit = corner + outgoing * (radius / outLength);

                AddSegment(new NavMeshSegment(cursor, entry));
                AddSegment(new NavMeshSegment(entry, corner, exit));
                cursor = exit;
            }

            AddSegment(new NavMeshSegment(cursor, nodes[nodes.Length - 1]));
        }

        public ManualDriveInput GetDriveInput(float2 position, float2 forward)
        {
            float2 direction = GetDirection(position);
            float magnitudeSq = math.lengthsq(direction);
            if (magnitudeSq == 0) return default;

            float alignment = math.dot(forward, direction) * math.rsqrt(magnitudeSq);
            return new ManualDriveInput
            {
                IsModern = true,
                Direction = direction,
                TurnInPlace = alignment < MIN_FORWARD_ALIGNMENT
            };
        }

        public float2 GetDirection(float2 position)
        {
            if (_index == _count) return default;

            NavMeshSegment segment = _segments[_index];
            float segmentLeft = segment.Length - segment.Project(position);

            while (_index < _count - 1 && segmentLeft <= ARRIVAL_RADIUS &&
                   math.distancesq(position, segment.End) <= LOOKAHEAD * LOOKAHEAD)
            {
                _remaining -= segment.Length;
                segment = _segments[++_index];
                segmentLeft = segment.Length - segment.Project(position);
            }

            bool isLast = _index == _count - 1;

            if (isLast && math.distancesq(position, segment.End) <=
                ARRIVAL_RADIUS * ARRIVAL_RADIUS)
            {
                _index = _count;
                return default;
            }

            float horizon = segment.IsCurved ? LOOKAHEAD : CELL_SIZE;
            float2 target = segment.Sample(
                math.min(segment.Length, segment.Length - segmentLeft + horizon));

            float cornerLimit = segment.IsCurved ? CORNER_THROTTLE : 1;

            if (isLast == false)
            {
                NavMeshSegment next = _segments[_index + 1];

                if (segmentLeft < LOOKAHEAD &&
                    math.distancesq(position, segment.End) <= LOOKAHEAD * LOOKAHEAD)
                {
                    target = next.Sample(
                        math.min(LOOKAHEAD - segmentLeft, next.Length));
                }

                if (next.IsCurved)
                {
                    float approach = math.saturate(segmentLeft / CELL_SIZE);

                    cornerLimit = math.min(
                        cornerLimit, math.lerp(CORNER_THROTTLE, 1, approach));
                }
            }

            float2 offset = target - position;

            if (segment.IsCurved == false && segmentLeft >= LOOKAHEAD)
            {
                float2 center = segment.Sample(segment.Length - segmentLeft);
                float driftSq = math.distancesq(position, center);

                if (driftSq <= TRACK_TOLERANCE * TRACK_TOLERANCE)
                    offset = target - center;
            }

            float distanceLeft = math.max(math.length(offset),
                _remaining - segment.Length + segmentLeft);

            float arrivalLimit = math.saturate(distanceLeft / CELL_SIZE);

            return math.normalizesafe(offset) * math.min(cornerLimit, arrivalLimit);
        }

        private void AddSegment(NavMeshSegment segment)
        {
            if (segment.Length <= 0) return;

            _segments[_count++] = segment;
            _remaining += segment.Length;
        }
    }
}
