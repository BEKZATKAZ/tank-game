using Tanks.Server.Entities;
using Tanks.Shared;
using Tanks.Shared.Entities;
using Tanks.Shared.Playground;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Playground
{
    public sealed class PlaygroundEntitySpawner :
        NetworkComponent<IPlaygroundEntitySpawn>
    {
        public PlaygroundEntitySpawner(IEntitySpawner spawner)
        {
            _spawner = spawner;
        }

        private const int CHECK_INTERVAL_TICKS = 40;
        private const int RESPAWN_CHECKS = 4;

        private readonly IEntitySpawner _spawner;

        private SpawnableEntity _instance;
        private int _remainingChecks = 1;

        protected override void OnTick(int tick, float tickDelta)
        {
            if (Behaviour.Prefab == false || _remainingChecks == 0) return;
            if (tick % CHECK_INTERVAL_TICKS != 0) return;
            if (_instance != null && _instance.IsSpawned) return;

            float2 position = Transform.WorldPosition;

            if (Physics2D.OverlapBox(position, Vector2.one, angle: 0))
            {
                _remainingChecks = RESPAWN_CHECKS;
                return;
            }

            if (--_remainingChecks > 0) return;

            _instance = _spawner.Spawn(
                Behaviour.Prefab, position: position, rotation: Transform.WorldRotation);

            _remainingChecks = Behaviour.CanRespawn ? RESPAWN_CHECKS : 0;
        }
    }
}
