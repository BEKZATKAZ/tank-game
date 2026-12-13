using System;
using Tanks.Shared.Adapters;
using Tanks.Shared.Weapons.Projectiles;
using Tanks.Utils;
using Unity.Mathematics;

namespace Tanks.Client.Weapons.Projectiles
{
    public struct ProjectileSnapshot
    {
        public float2 Position;
        public Angle Rotation;
    }

    public sealed class ProjectileReconciliation : IDisposable
    {
        public ProjectileReconciliation(
            IProjectileBehaviour projectile,
            float positionThreshold = 0.001f,
            float degreeThreshold = 10)
        {
            _tickSnapshots = new RingBuffer<ProjectileSnapshot>(128);
            _projectile = projectile;
            _positionThreshold = positionThreshold;
            _degreeThreshold = degreeThreshold;
        }

        private readonly RingBuffer<ProjectileSnapshot> _tickSnapshots;
        private readonly IProjectileBehaviour _projectile;
        private readonly float _positionThreshold;
        private readonly float _degreeThreshold;

        private int _lastServerTick;
        private int _currentTick;

        private ProjectileSnapshot CaptureSnapshot(ITransform transform)
        {
            return new ProjectileSnapshot
            {
                Position = transform.WorldPosition,
                Rotation = transform.WorldRotation
            };
        }

        public void Reset(int tick, ITransform predictedTransform)
        {
            _tickSnapshots[tick] = CaptureSnapshot(predictedTransform);
        }

        public bool TryReconcile(
            ITransform predictedTransform,
            ProjectileSnapshotFromServer snapshot,
            LaunchCallbacks launchCallbacks,
            float tickDelta,
            out float2 positionError)
        {
            positionError = default;

            if (_lastServerTick >= snapshot.ServerTick) return false;

            _lastServerTick = snapshot.ServerTick;
            ref ProjectileSnapshot start = ref _tickSnapshots[snapshot.ServerTick];

            float posDiff = math.distance(start.Position, snapshot.ServerPosition);
            float angDiff = math.abs(start.Rotation.Degrees - snapshot.ServerRotation.Degrees);

            if (posDiff < _positionThreshold && angDiff < _degreeThreshold) return false;

            predictedTransform.WorldPosition = snapshot.ServerPosition;
            predictedTransform.WorldRotation = snapshot.ServerRotation;

            // Replay simulation
            for (int i = snapshot.ServerTick; i < _currentTick; i++)
            {
                float age = snapshot.ServerElapsed + (i - snapshot.ServerTick) * tickDelta;

                _projectile.Simulate(launchCallbacks, predictedTransform, tickDelta, age);
            }

            float2 predictedPosition = predictedTransform.WorldPosition;
            positionError = _projectile.Transform.WorldPosition - predictedPosition;

            return true;
        }

        public void Tick(int tick, ITransform predictedTransform)
        {
            _tickSnapshots[tick] = CaptureSnapshot(predictedTransform);
            _currentTick = tick;
        }

        public void Dispose()
        {
            _tickSnapshots.Dispose();
        }
    }
}
