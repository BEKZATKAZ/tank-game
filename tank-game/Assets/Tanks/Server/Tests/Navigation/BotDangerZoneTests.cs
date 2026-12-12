using NSubstitute;
using NUnit.Framework;
using System;
using Tanks.Server.AI;
using Tanks.Server.AI.Navigation;
using Tanks.Server.GameModes;
using Tanks.Shared.Entities;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tanks.Server.Tests.Navigation
{
    public sealed class BotDangerZoneTests
    {
        private const int CELL = NavigationGridService.NODE_SIZE;
        private INavigationGridService _grid;
        private DangerZoneBounds _bounds;
        private AStarPathfindingService _paths;
        private IBotDangerZoneService _service;

        [SetUp]
        public void SetUp()
        {
            _grid = Substitute.For<INavigationGridService>();
            _grid.GridResolution.Returns(new int2(4, 3));
            _bounds = new DangerZoneBounds();
            _paths = new AStarPathfindingService(_grid);
            _service = new BotDangerZoneService(
                _bounds, new AgentRoutePlanner(_paths), _paths);
        }

        [Test]
        public void Shrink_InvalidatesPreviouslySafeRouteUsingTankFootprint()
        {
            float2 start = Center(1, 1);
            float2 target = Center(2, 1);
            float footprint = CELL * 0.25f;
            float2[] route = { target };

            Assert.That(_service.IsRouteSafe(start, route, footprint), Is.True);

            _bounds.Publish(new Rect(0, 0, target.x + footprint * 0.5f, CELL * 3));

            Assert.That(_service.IsPositionSafe(start, footprint), Is.True);
            Assert.That(_service.IsPositionSafe(target, footprint), Is.False);
            Assert.That(_service.IsRouteSafe(start, route, footprint), Is.False);
            Assert.That(
                _service.TryBuildSafeRoute(start, target, route, footprint).NodeCount,
                Is.Zero);
        }

        [Test]
        public void ConstrainedRoute_RejectsDetourOutsideSafeStrip()
        {
            _grid.GetNodeAt(new int2(1, 1)).Returns(new BakedNode(NodeAvailability.Blocking));
            float2[] route = new float2[12];
            float2 start = Center(0, 1);
            float2 target = Center(2, 1);
            Rect strip = new Rect(0, CELL, CELL * 4, CELL);

            PathResult unrestricted = _paths.BuildPath(start, target, route);
            PathResult constrained = _paths.BuildPath(start, target, route, allowed: strip);

            Assert.That(unrestricted.ReachedDestination, Is.True);
            Assert.That(constrained.ReachedDestination, Is.False);
        }

        [Test]
        public void Escape_FindsReachableSafeCenterWhenNearestCellIsBlocked()
        {
            _grid.GetNodeAt(new int2(2, 1)).Returns(new BakedNode(NodeAvailability.Blocking));
            _bounds.Publish(new Rect(CELL * 2, 0, CELL * 2, CELL * 3));
            float2 start = Center(1, 1);
            float2[] route = new float2[12];

            PathResult escape = _service.TryBuildEscapeRoute(start, route, CELL * 0.25f);

            Assert.That(escape.NodeCount, Is.GreaterThan(1));
            Assert.That(escape.Endpoint, Is.Not.EqualTo(Center(2, 1)));
            Assert.That(_service.IsPositionSafe(escape.Endpoint.Value, CELL * 0.25f),
                Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Escape_PrefersWideDetourButUsesOnlyAvailableOpening(bool closeDetour)
        {
            Vector2 origin = new Vector2(300, 300);
            Vector2 mapSize = new Vector2(9, 8) * CELL;
            float wallX = origin.x + CELL * 3;
            float wallTop = origin.y + (closeDetour ? mapSize.y : CELL * 5);
            Rect safeArea = new Rect(
                origin.x + CELL * 5, origin.y, CELL * 4, mapSize.y);

            GameObject mimic = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/Tanks/Prefabs/Mimic.prefab");

            float2 hullSize = mimic.GetComponent<EntityBehaviour>().Size;
            float footprint = math.length(hullSize / 2);
            float hullWidth = math.cmin(hullSize);
            float opening = closeDetour
                ? math.lerp(hullWidth, footprint * 2, 0.5f)
                : math.lerp(CELL, hullWidth, 0.5f);

            float gapPadding = (opening - CELL) * 0.5f;
            float2 start = (float2)origin + Center(1, 2);
            float2[] shortRoute = new float2[9 * 8];
            float2[] escapeRoute = new float2[shortRoute.Length];
            using NavigationGridService grid = new NavigationGridService(new MessageBus());
            AStarPathfindingService paths = new AStarPathfindingService(grid);
            BotDangerZoneService zone =
                new BotDangerZoneService(_bounds, new AgentRoutePlanner(paths), paths);

            GameObject lower = CreateWall(wallX, origin.y, CELL * 2 - gapPadding);
            float upperWallBottom = origin.y + CELL * 3 + gapPadding;
            GameObject upper = CreateWall(wallX, upperWallBottom, wallTop - upperWallBottom);

            try
            {
                Physics2D.SyncTransforms();
                grid.Handle(new TilemapGenerated
                {
                    Bounds = new Bounds(origin + mapSize / 2, mapSize)
                }, null);
                _bounds.Publish(safeArea);
                float wallCenter = wallX + CELL * 0.5f;

                PathResult shortPath = paths.FindNearestInArea(
                    start, safeArea, shortRoute);

                PathResult escape = zone.TryBuildEscapeRoute(
                    start, escapeRoute, footprint);

                Assert.That(grid.GetNodeAt(new int2(3, 2)).Availability,
                    Is.EqualTo(NodeAvailability.Free));
                Assert.That(shortPath.ReachedDestination, Is.True);
                Assert.That(Array.Exists(shortRoute,
                    point => point.x == wallCenter && point.y < wallTop), Is.True,
                    string.Join(", ", shortRoute.AsSpan(0, shortPath.NodeCount).ToArray()));
                Assert.That(escape.ReachedDestination, Is.True);
                Assert.That(Array.Exists(escapeRoute,
                    point => point.x == wallCenter && point.y > wallTop),
                    Is.EqualTo(closeDetour == false));
                Assert.That(Array.Exists(escapeRoute,
                    point => point.x == wallCenter && point.y < wallTop),
                    Is.EqualTo(closeDetour));
            }
            finally
            {
                Object.DestroyImmediate(lower);
                Object.DestroyImmediate(upper);
            }
        }

        [Test]
        public void CollapsedZone_StaysActiveWithoutAnEscapeDestination()
        {
            _bounds.Publish(new Rect(CELL, CELL, 0, 0));
            float2 start = Center(0, 0);
            float2[] route = new float2[4];

            Assert.That(_bounds.IsActive, Is.True);
            Assert.That(_service.IsPositionSafe(start, 0), Is.False);
            Assert.That(_service.TryBuildEscapeRoute(start, route, 0).NodeCount, Is.Zero);
        }

        private static GameObject CreateWall(float x, float y, float height)
        {
            GameObject wall = new GameObject("Escape route wall");

            wall.transform.position = new Vector2(x + CELL * 0.5f, y + height * 0.5f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(CELL, height);
            return wall;
        }

        private static float2 Center(int x, int y)
        {
            return new float2(x + 0.5f, y + 0.5f) * CELL;
        }
    }
}
