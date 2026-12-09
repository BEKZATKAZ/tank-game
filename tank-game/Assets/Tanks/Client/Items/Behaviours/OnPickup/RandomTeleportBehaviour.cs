using Tanks.Shared.Generation;
using Tanks.Shared.Items.Behaviours;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Client.Items.Behaviours.OnPickup
{
    [ItemBehaviour("random-teleport")]
    public sealed class RandomTeleportBehaviour : ItemBehaviourBase
    {
        public RandomTeleportBehaviour(ICurrentTilemapService tilemap)
        {
            _tilemap = tilemap;
        }

        private readonly ICurrentTilemapService _tilemap;

        public override void OnPickup()
        {
            if (_tilemap.Current is not TilemapGenerated generated) return;

            int wallWidth = generated.Settings.WallWidth;
            int minDistance = wallWidth * 4;
            int attempts = 0;

            float2 initialPosition = Owner.Transform.WorldPosition;
            float2 position = initialPosition;

            while (attempts++ < 100)
            {
                float2 coords = new float2(
                    UnityEngine.Random.Range(0, generated.Resolution.x),
                    UnityEngine.Random.Range(0, generated.Resolution.y));

                position = coords * (wallWidth * 2) + wallWidth * 1.5f;

                // Prevent teleporting too close or in place
                if (math.distance(initialPosition, position) < minDistance) continue;

                float angle = Owner.Transform.WorldRotation.Degrees;
                if (Physics2D.OverlapBox(position, Owner.Entity.Size * 1.5f, angle))
                {
                    continue;
                }

                break;
            }

            Owner.Transform.WorldPosition = position;
        }
    }
}
