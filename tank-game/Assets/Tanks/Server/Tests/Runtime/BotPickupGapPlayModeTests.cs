#if UNITY_EDITOR
using NUnit.Framework;
using Tanks.Server.AI;
using Tanks.Server.AI.Navigation;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Tests.Runtime
{
    public sealed class BotPickupGapPlayModeTests
    {
        private const int CELL = NavigationGridService.NODE_SIZE;
        private const int ORIGIN = 100;

        [Test]
        public void PickupGap_TargetsCrateOnlyWhenTankCannotFit()
        {
            float2 start = new float2(ORIGIN);
            GameObject bot = new GameObject("Wide bot");
            bot.transform.position = new Vector3(start.x, start.y);
            bot.layer = 3;
            EntityBehaviour entity = bot.AddComponent<EntityBehaviour>();
            Rigidbody2D body = bot.AddComponent<Rigidbody2D>();
            BoxCollider2D hull = bot.AddComponent<BoxCollider2D>();
            hull.size = Vector2.one * 1.5f;
            PickupBehaviour pickup = CreatePickup(start + new float2(CELL * 3, 0));
            GameObject upper = CreateCrate(start + new float2(CELL, 0.9f));
            GameObject lower = CreateCrate(start + new float2(CELL, -0.9f));

            try
            {
                BotCombat combat = new BotCombat();
                combat.Initialize(body);
                Physics2D.SyncTransforms();

                Transform aim = combat.FindAim(entity, pickup.transform);

                Assert.That(aim, Is.EqualTo(upper.transform).Or.EqualTo(lower.transform));

                hull.size = Vector2.one * 0.5f;
                Physics2D.SyncTransforms();

                Assert.That(combat.FindAim(entity, pickup.transform), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(bot);
                Object.DestroyImmediate(pickup.gameObject);
                Object.DestroyImmediate(upper);
                Object.DestroyImmediate(lower);
            }
        }

        private static GameObject CreateCrate(float2 position)
        {
            GameObject crate = new GameObject("Pickup blocker");
            crate.layer = 3;
            crate.transform.position = new Vector3(position.x, position.y);
            crate.AddComponent<BoxCollider2D>();
            crate.AddComponent<HealthBehaviour>();
            crate.AddComponent<CrateBehaviour>();

            return crate;
        }

        private static PickupBehaviour CreatePickup(float2 position)
        {
            GameObject pickup = new GameObject("Danger zone test pickup");
            pickup.transform.position = new Vector3(position.x, position.y);
            return pickup.AddComponent<PickupBehaviour>();
        }
    }
}
#endif
