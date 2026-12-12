using NSubstitute;
using NUnit.Framework;
using Tanks.Server.AI;
using Tanks.Server.AI.Navigation;
using Tanks.Server.GameModes;
using Unity.Mathematics;
using UnityEngine;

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

        private static float2 Center(int x, int y)
        {
            return new float2(x + 0.5f, y + 0.5f) * CELL;
        }
    }
}
