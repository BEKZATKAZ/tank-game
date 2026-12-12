#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using NSubstitute;
using NUnit.Framework;
using Tanks.Editor.TestHelpers;
using Tanks.Server.AI;
using Tanks.Server.AI.Navigation;
using Tanks.Server.GameModes;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Input;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Teams;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using VContainer;

namespace Tanks.Server.Tests.Runtime
{
    public sealed class BotDangerZonePlayModeTests
    {
        private const int CELL = NavigationGridService.NODE_SIZE;
        private const int ORIGIN = 100;

        private static GameObject CreateEnemy(float2 position)
        {
            GameObject crate = new GameObject("Visible enemy");
            crate.layer = 3;
            crate.transform.position = new Vector3(position.x, position.y);
            crate.AddComponent<BoxCollider2D>();
            crate.AddComponent<HealthBehaviour>();
            // This stand-in is never network-spawned, but the AI still identifies it.
            crate.AddComponent<TeamParticipantBehaviour>().enabled = false;

            return crate;
        }

        [UnityTest]
        public IEnumerator Bot_IgnoresHazardousPickup_EscapesAndResumesPursuit()
        {
            float2 start = Center(2, 1);
            GameObject bot = new GameObject("Danger zone test bot");
            bot.SetActive(false);
            bot.transform.position = new Vector3(start.x, start.y);

            EntityBehaviour entity = bot.AddComponent<EntityBehaviour>();
            bot.AddComponent<ItemOwnerBehaviour>();
            AgentNavigationComponent mover = bot.AddComponent<AgentNavigationComponent>();
            AgentGraphInitializer context = bot.AddComponent<AgentGraphInitializer>();
            IInputProviderComponent<ManualDriveInput> input =
                bot.GetComponent<AgentInputProviderComponent>();

            Object graph = AssetDatabase.LoadAllAssetsAtPath("Assets/Tanks/Server/AI/Bot.asset")
                .Single(asset => asset.GetType().FullName == "Unity.Behavior.BehaviorGraph");
            context.SetPrivateField("_graph", graph);
            context.SetPrivateField("_entity", entity);
            context.SetPrivateField("_navigation", mover);

            PickupBehaviour hazardous = CreatePickup(start - new float2(0, CELL * 0.5f));
            PickupBehaviour beforeShrink = CreatePickup(Center(1, 1));
            PickupBehaviour afterShrink = CreatePickup(Center(5, 1));
            GameObject enemy = CreateEnemy(Center(4, 1));
            float2 wallPosition = Center(3, 1);
            GameObject wall = new GameObject("Sight blocker");
            wall.SetActive(false);
            wall.transform.position = new Vector3(wallPosition.x, wallPosition.y);
            wall.AddComponent<BoxCollider2D>();
            IPickupSpawnBehaviour spawner = Substitute.For<IPickupSpawnBehaviour>();
            IItemDatabase items = Substitute.For<IItemDatabase>();
            IItemConfig item = Substitute.For<IItemConfig>();
            INavigationGridService grid = Substitute.For<INavigationGridService>();

            spawner.GetActivePickups()
                .Returns(new IPickupBehaviour[] { hazardous, beforeShrink, afterShrink });
            items.Get(default).Returns(item);
            grid.GridOrigin.Returns(new float2(ORIGIN));
            grid.GridResolution.Returns(new int2(6, 3));
            DangerZoneBounds bounds = new DangerZoneBounds();
            AStarPathfindingService paths = new AStarPathfindingService(grid);
            AgentRoutePlanner planner = new AgentRoutePlanner(paths);
            IBotDangerZoneService zone = new BotDangerZoneService(bounds, planner, paths);
            ContainerBuilder builder = new ContainerBuilder();

            builder.RegisterInstance(spawner);
            builder.RegisterInstance(items);
            builder.RegisterInstance(zone);
            using IObjectResolver container = builder.Build();

            try
            {
                mover.Construct(planner);
                context.Construct(container);
                float minY = start.y - CELL * 0.5f;
                bounds.Publish(Rect.MinMaxRect(
                    ORIGIN, minY, ORIGIN + CELL * 6, ORIGIN + CELL * 3));
                bot.SetActive(true);

                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;

                Assert.That(input.Read().Direction.x, Is.Positive);

                beforeShrink.gameObject.SetActive(false);
                afterShrink.gameObject.SetActive(false);
                wall.SetActive(true);
                Physics2D.SyncTransforms();

                yield return null;
                yield return new WaitForFixedUpdate();

                Assert.That(mover.IsHoldingPosition, Is.False);

                yield return new WaitUntil(() => mover.IsHoldingPosition,
                    System.TimeSpan.FromSeconds(10),
                    () => Assert.Fail("The bot kept pursuing the hidden target."));

                wall.SetActive(false);
                enemy.SetActive(false);
                beforeShrink.gameObject.SetActive(true);
                afterShrink.gameObject.SetActive(true);
                Physics2D.SyncTransforms();
                mover.HoldPosition();

                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;

                Assert.That(input.Read().Direction.x, Is.Negative);

                bounds.Publish(Rect.MinMaxRect(
                    ORIGIN + CELL * 3, minY, ORIGIN + CELL * 6, ORIGIN + CELL * 3));

                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;

                Assert.That(input.Read().Direction.x, Is.Positive);

                float2 inside = Center(3, 1);
                bot.transform.position = new Vector3(inside.x, inside.y);

                yield return null;
                yield return new WaitForFixedUpdate();
                yield return null;

                Assert.That(mover.IsFollowing(
                    afterShrink.Transform.WorldPosition, mover.Travel), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(bot);
                Object.DestroyImmediate(hazardous.gameObject);
                Object.DestroyImmediate(beforeShrink.gameObject);
                Object.DestroyImmediate(afterShrink.gameObject);
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(wall);
            }
        }

        private static float2 Center(int x, int y)
        {
            return ORIGIN + new float2(x + 0.5f, y + 0.5f) * CELL;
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
