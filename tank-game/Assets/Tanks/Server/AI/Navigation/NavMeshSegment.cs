using Unity.Mathematics;

namespace Tanks.Server.AI.Navigation
{
    internal readonly struct NavMeshSegment
    {
        public NavMeshSegment(float2 start, float2 end)
        {
            _start = start;
            _control = (start + end) * 0.5f;
            End = end;
            Length = math.distance(start, end);
            _distances = default;
        }

        public NavMeshSegment(float2 start, float2 control, float2 end)
        {
            _start = start;
            _control = control;
            End = end;
            _distances = default;
            Length = 0;

            float2 first = Evaluate(0.25f);
            float2 second = Evaluate(0.5f);
            float2 third = Evaluate(0.75f);
            float a = math.distance(start, first);
            float b = a + math.distance(first, second);
            float c = b + math.distance(second, third);

            Length = c + math.distance(third, end);
            _distances = new float3(a, b, c);
        }

        public float2 End { get; }
        public float2 Control => _control;
        public float Length { get; }
        public bool IsCurved => _distances.x > 0;

        private readonly float2 _start;
        private readonly float2 _control;
        private readonly float3 _distances;

        public float2 Sample(float distance)
        {
            if (IsCurved == false) return math.lerp(_start, End, distance / Length);

            if (distance < _distances.x)
                return SampleInterval(distance, 0, _distances.x, 0);

            if (distance < _distances.y)
                return SampleInterval(distance, _distances.x, _distances.y, 0.25f);

            if (distance < _distances.z)
                return SampleInterval(distance, _distances.y, _distances.z, 0.5f);

            return SampleInterval(distance, _distances.z, Length, 0.75f);
        }

        public float Project(float2 position)
        {
            if (IsCurved == false)
                return ProjectOnChord(position, _start, End) * Length;

            float2 previous = _start;
            float previousDistance = 0;
            float closestSq = float.PositiveInfinity;
            float progress = 0;

            for (int i = 1; i <= 4; i++)
            {
                float2 point = i == 4 ? End : Evaluate(i * 0.25f);
                float distance = i == 4 ? Length : _distances[i - 1];
                float fraction = ProjectOnChord(position, previous, point);
                float2 projection = math.lerp(previous, point, fraction);
                float distanceSq = math.distancesq(position, projection);

                if (distanceSq < closestSq)
                {
                    closestSq = distanceSq;
                    progress = math.lerp(previousDistance, distance, fraction);
                }

                previous = point;
                previousDistance = distance;
            }

            return progress;
        }

        private static float ProjectOnChord(
            float2 position,
            float2 start,
            float2 end)
        {
            float2 chord = end - start;
            float lengthSq = math.lengthsq(chord);

            return lengthSq > 0
                ? math.saturate(math.dot(position - start, chord) / lengthSq)
                : 0;
        }

        private float2 SampleInterval(float distance, float from, float to, float t)
        {
            return Evaluate(t + (distance - from) / (to - from) * 0.25f);
        }

        private float2 Evaluate(float t)
        {
            float2 first = math.lerp(_start, _control, t);
            float2 second = math.lerp(_control, End, t);

            return math.lerp(first, second, t);
        }
    }
}
