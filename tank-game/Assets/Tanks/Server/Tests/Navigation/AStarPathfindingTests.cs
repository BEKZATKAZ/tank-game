using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Tanks.Server.AI.Navigation;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Tanks.Server.Tests.Navigation
{
    public sealed class AStarPathfindingTests
    {
        private const int CELL_SIZE = NavigationGridService.NODE_SIZE;

        private readonly float2 _origin = new float2(-64, 64);
        private readonly List<GameObject> _walls = new List<GameObject>();
        private MessageBus _bus;
        private NavigationGridService _grid;
        private AStarPathfindingService _pathfinding;

        [SetUp]
        public void SetUp()
        {
            _bus = new MessageBus();
            _grid = new NavigationGridService(_bus);
            _pathfinding = new AStarPathfindingService(_grid);
        }

        [TearDown]
        public void TearDown()
        {
            _grid.Dispose();

            foreach (GameObject wall in _walls) Object.DestroyImmediate(wall);

            _walls.Clear();
        }

        [Test]
        public void BuildPath_UsesDiagonalsAndReturnsCentersInCallerOrder()
        {
            Bake(3, 3);
            float2[] buffer = new float2[4];
            float2 start = Center(0, 0) - CELL_SIZE * 0.25f;
            float2 end = Center(2, 2) + CELL_SIZE * 0.25f;

            PathResult result = _pathfinding.BuildPath(start, end, buffer);

            Assert.That(result.NodeCount, Is.EqualTo(3));
            Assert.That(buffer[0], Is.EqualTo(Center(0, 0)));
            Assert.That(buffer[1], Is.EqualTo(Center(1, 1)));
            Assert.That(buffer[2], Is.EqualTo(Center(2, 2)));
            Assert.That(buffer[3], Is.EqualTo(default(float2)));
        }

        [Test]
        public void BuildPath_TakesShortestDetourWithoutCuttingCorners()
        {
            AddWall(1, 1);
            Bake(3, 3);
            float2[] buffer = new float2[9];
            float2 start = Center(0, 0);
            float2 end = Center(2, 2);

            PathResult result = _pathfinding.BuildPath(start, end, buffer);

            Assert.That(result.NodeCount, Is.EqualTo(5));
            Assert.That(buffer[0], Is.EqualTo(start));
            Assert.That(buffer[result.NodeCount - 1], Is.EqualTo(end));

            for (int i = 1; i < result.NodeCount; i++)
            {
                Assert.That(buffer[i], Is.Not.EqualTo(Center(1, 1)));

                float2 step = math.abs(buffer[i] - buffer[i - 1]);

                Assert.That(step.x + step.y, Is.EqualTo(CELL_SIZE));
            }
        }

        [Test]
        public void BuildPath_ApproachesBlockedDestination()
        {
            AddWall(2, 0);
            Bake(3, 1);
            float2[] buffer = new float2[3];
            float2 start = Center(0, 0);
            float2 end = Center(2, 0);

            PathResult route = _pathfinding.BuildPath(start, end, buffer);

            Assert.That(route.NodeCount, Is.EqualTo(2));
            Assert.That(buffer[1], Is.EqualTo(Center(1, 0)));
            Assert.That(route.HasMoreNodes, Is.False);
        }

        [Test]
        public void BuildPath_UsesNearestReachableCenterAcrossDisconnectedRegions()
        {
            for (int y = 0; y < 3; y++) AddWall(3, y);

            Bake(5, 3);
            float2[] buffer = new float2[2];

            PathResult prefix = _pathfinding.BuildPath(
                Center(0, 0), Center(4, 2), buffer, allowPartial: true);

            Assert.That(prefix.HasMoreNodes, Is.True);
            Assert.That(prefix.Endpoint, Is.EqualTo(Center(2, 2)));
            Assert.That(buffer[1], Is.EqualTo(Center(1, 1)));

            PathResult final = _pathfinding.BuildPath(
                buffer[1], Center(4, 2), buffer);

            Assert.That(final.HasMoreNodes, Is.False);
            Assert.That(buffer[1], Is.EqualTo(Center(2, 2)));
        }

        [Test]
        public void BuildPath_OutsideGoalUsesNearestReachableBoundary()
        {
            Bake(3, 2);
            float2[] buffer = new float2[4];

            PathResult result = _pathfinding.BuildPath(
                Center(0, 0), Center(8, 1), buffer);

            Assert.That(buffer[result.NodeCount - 1], Is.EqualTo(Center(2, 1)));
        }

        [Test]
        public void BuildPath_RequiresValidStartAndStopsAtIsolatedStart()
        {
            float2 start = Center(0, 0);
            float2 end = Center(1, 1);
            float2 wall = Center(1, 0);
            float2 outside = Center(-1, 0);
            float2[] buffer = new float2[4];

            PathResult beforeBake = _pathfinding.BuildPath(start, end, buffer);

            Assert.That(beforeBake.NodeCount, Is.Zero);

            AddWall(1, 0);
            AddWall(0, 1);
            Bake(2, 2);

            PathResult unreachable = _pathfinding.BuildPath(start, end, buffer);
            PathResult blockedEnd = _pathfinding.BuildPath(start, wall, buffer);
            PathResult blockedStart = _pathfinding.BuildPath(wall, end, buffer);
            PathResult outsideGrid = _pathfinding.BuildPath(outside, end, buffer);

            Assert.That(unreachable.NodeCount, Is.EqualTo(1));
            Assert.That(blockedEnd.NodeCount, Is.EqualTo(1));
            Assert.That(blockedStart.NodeCount, Is.Zero);
            Assert.That(outsideGrid.NodeCount, Is.Zero);
            Assert.That(buffer[0], Is.EqualTo(start));

            PathResult sameCell = _pathfinding.BuildPath(start, start, buffer);

            Assert.That(sameCell.NodeCount, Is.EqualTo(1));
            Assert.That(buffer[0], Is.EqualTo(start));
        }

        [TestCase(0)]
        [TestCase(2)]
        public void BuildPath_WarnsAndWritesOnlyThePrefixThatFits(int capacity)
        {
            Bake(3, 1);
            float2[] buffer = new float2[capacity];
            float2 start = Center(0, 0);
            float2 end = Center(2, 0);

            LogAssert.Expect(LogType.Warning, new Regex("waypoint buffer"));

            PathResult result = _pathfinding.BuildPath(start, end, buffer);

            Assert.That(result.NodeCount, Is.EqualTo(buffer.Length));
            Assert.That(result.HasMoreNodes, Is.True);

            for (int i = 0; i < buffer.Length; i++)
                Assert.That(buffer[i], Is.EqualTo(Center(i, 0)));
        }

        [Test]
        public void BuildPath_ReportsWhetherAnIntentionallyPartialRouteContinues()
        {
            Bake(4, 1);
            float2[] buffer = new float2[2];
            float2 end = Center(3, 0);

            PathResult prefix = _pathfinding.BuildPath(
                Center(0, 0), end, buffer, allowPartial: true);

            Assert.That(prefix.NodeCount, Is.EqualTo(buffer.Length));
            Assert.That(prefix.HasMoreNodes, Is.True);
            Assert.That(buffer[1], Is.EqualTo(Center(1, 0)));

            PathResult final = _pathfinding.BuildPath(
                Center(2, 0), end, buffer, allowPartial: true);

            Assert.That(final.NodeCount, Is.EqualTo(buffer.Length));
            Assert.That(final.HasMoreNodes, Is.False);
            Assert.That(buffer[1], Is.EqualTo(end));
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void BuildPath_ReusesStorageAcrossSearchesAndReadsTheLatestBake()
        {
            Bake(3, 3);
            float2 first = Center(0, 0);
            float2 last = Center(2, 2);
            float2[] buffer = new float2[9];

            _pathfinding.BuildPath(first, last, buffer);
            _pathfinding.BuildPath(last, first, buffer);

            long before = GC.GetAllocatedBytesForCurrentThread();
            PathResult result = _pathfinding.BuildPath(last, first, buffer);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;

            Assert.That(allocated, Is.Zero);
            Assert.That(result.NodeCount, Is.EqualTo(3));
            Assert.That(buffer[0], Is.EqualTo(last));
            Assert.That(buffer[2], Is.EqualTo(first));

            AddWall(1, 1);
            Bake(3, 3);

            result = _pathfinding.BuildPath(last, first, buffer);

            Assert.That(result.NodeCount, Is.EqualTo(5));
        }

        private void AddWall(int x, int y)
        {
            float2 center = Center(x, y);
            GameObject wall = new GameObject("Navigation wall");

            wall.transform.position = new Vector3(center.x, center.y);
            BoxCollider2D collider = wall.AddComponent<BoxCollider2D>();

            collider.size = Vector2.one * (CELL_SIZE * 0.5f);
            _walls.Add(wall);
        }

        private void Bake(int width, int height)
        {
            Vector3 size = new Vector3(width, height) * CELL_SIZE;
            Vector3 center = new Vector3(_origin.x, _origin.y) + size * 0.5f;
            Bounds bounds = new Bounds(center, size);

            Physics2D.SyncTransforms();
            _bus.Publish(new TilemapGenerated { Bounds = bounds }, null);
        }

        private float2 Center(int x, int y)
        {
            return _origin + (new float2(x, y) + 0.5f) * CELL_SIZE;
        }
    }
}
