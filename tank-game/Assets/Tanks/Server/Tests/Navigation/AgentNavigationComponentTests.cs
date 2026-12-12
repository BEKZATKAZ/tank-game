using System;
using System.Reflection;
using NUnit.Framework;
using Tanks.Server.AI;
using Tanks.Server.AI.Navigation;
using Tanks.Shared.Generation;
using Tanks.Shared.Input;
using Tanks.Shared.Messaging;
using Unity.Mathematics;
using UnityEngine;
using VContainer;
using Object = UnityEngine.Object;

namespace Tanks.Server.Tests.Navigation
{
    public sealed class AgentNavigationComponentTests
    {
        private const float STEP = 0.02f;
        private const int CELL = NavigationGridService.NODE_SIZE;
        private const BindingFlags PRIVATE_INSTANCE =
            BindingFlags.Instance | BindingFlags.NonPublic;

        private GameObject _object;
        private GameObject _wall;
        private AgentNavigationComponent _agent;
        private NavMeshTestPathfinder _pathfinder;
        private IInputProviderComponent<ManualDriveInput> _input;
        private Action<float> _tick;
        private IObjectResolver _container;

        [SetUp]
        public void SetUp()
        {
            _object = new GameObject("Navigation agent");

            _input = _object.AddComponent<AgentInputProviderComponent>();
            _agent = _object.AddComponent<AgentNavigationComponent>();
            _pathfinder = new NavMeshTestPathfinder();
            ContainerBuilder builder = new ContainerBuilder();

            builder.RegisterInstance<IPathfindingService>(_pathfinder);
            builder.Register<AgentRoutePlanner>(Lifetime.Singleton);
            builder.RegisterInstance<IMessageBus>(new MessageBus());
            builder.Register<ICurrentTilemapService, CurrentTilemapService>(
                Lifetime.Singleton);
            _container = builder.Build();

            typeof(AgentNavigationComponent)
                .GetMethod("Awake", PRIVATE_INSTANCE)
                .Invoke(_agent, null);

            MethodInfo tick =
                typeof(AgentNavigationComponent).GetMethod("Tick", PRIVATE_INSTANCE);

            _tick = (Action<float>)tick.CreateDelegate(
                typeof(Action<float>), _agent);

            _container.Inject(_agent);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_object);
            if (_wall != null) Object.DestroyImmediate(_wall);
            _container.Dispose();
        }

        [Test]
        public void Tick_RemainsNeutralWithoutServerPathfinding()
        {
            _agent.Construct(null);
            _agent.SetDestination(new float2(CELL, 0));
            _tick(STEP);

            Assert.That(_input.Read(), Is.EqualTo(default(ManualDriveInput)));
            Assert.That(_pathfinder.Calls, Is.Zero);
        }

        [Test]
        public void PickupDestination_DrivesTowardPickupInsteadOfCellCenter()
        {
            float2 center = new float2(CELL, 0);
            float2 pickup = center + new float2(0, CELL * 0.25f);
            _pathfinder.Route = new[] { float2.zero, center };

            _agent.SetDestination(pickup, approachExactPosition: true);
            _tick(STEP);

            Assert.That(_input.Read().Direction.y, Is.GreaterThan(0));
        }

        [Test]
        public void HoldPosition_ClearsDriveAndAllowsSameDestinationToResume()
        {
            float2 goal = new float2(CELL * 2, 0);

            _agent.SetDestination(goal);
            _tick(STEP);
            _agent.HoldPosition();
            _tick(STEP);

            Assert.That(_agent.IsHoldingPosition, Is.True);
            Assert.That(_input.Read(), Is.EqualTo(default(ManualDriveInput)));

            _agent.SetDestination(goal);
            _tick(STEP);

            Assert.That(_agent.IsHoldingPosition, Is.False);
            Assert.That(_pathfinder.Destination, Is.EqualTo(goal));
            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
        }

        [Test]
        public void SetDestination_BuildsFirstImmediatelyAndCoalescesLaterChanges()
        {
            float2 first = new float2(CELL, 0);
            float2 latest = new float2(CELL * 3, 0);

            _agent.SetDestination(first);
            _tick(STEP);

            Assert.That(_pathfinder.Calls, Is.EqualTo(1));
            Assert.That(_pathfinder.Destination, Is.EqualTo(first));

            _agent.SetDestination(new float2(CELL * 2, 0));
            _agent.SetDestination(latest);
            _tick(0.49f);

            Assert.That(_pathfinder.Calls, Is.EqualTo(1));

            _tick(0.51f);

            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
            Assert.That(_pathfinder.Destination, Is.EqualTo(latest));

            _object.transform.position = new Vector3(latest.x, latest.y);
            _agent.SetDestination(latest);
            _tick(1);
            _tick(1);

            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
        }

        [Test]
        public void Navigation_RetriesBlockedRouteWithoutTargetMovement()
        {
            float2 goal = new float2(CELL * 4, 0);
            _wall = new GameObject("Blocked route");
            _wall.transform.position = new Vector3(goal.x * 0.5f, 0);
            _wall.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();

            _agent.SetDestination(goal);
            _tick(STEP);
            Assert.That(_input.Read().IsModern, Is.False);

            _wall.SetActive(false);
            Physics2D.SyncTransforms();
            _tick(1);
            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
            Assert.That(_input.Read().Direction.x, Is.Positive);
        }

        [Test]
        public void Navigation_ReplansWhenDrivingWithoutProgress()
        {
            float2 goal = new float2(CELL * 4, 0);
            _pathfinder.Route = new[] { default(float2), goal };
            _agent.SetDestination(goal);
            _tick(STEP);
            _tick(1);
            Assert.That(_pathfinder.Calls, Is.EqualTo(2));

            _object.transform.position = new Vector3(CELL, 0);
            _tick(1);
            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
        }

        [Test]
        public void PartialRoute_RefreshesFromTheCurrentPositionUntilComplete()
        {
            float2 goal = new float2(CELL * 40, 0);
            float2 currentPosition = new float2(CELL, 0);

            _pathfinder.Route = new[] { default(float2), currentPosition };
            _pathfinder.HasMoreNodes = true;
            _agent.SetDestination(goal);
            _tick(STEP);

            _object.transform.position = new Vector3(currentPosition.x, 0);
            _pathfinder.Route = new[] { currentPosition, goal };
            _pathfinder.HasMoreNodes = false;
            _tick(0.49f);

            Assert.That(_pathfinder.Calls, Is.EqualTo(1));

            _tick(0.51f);

            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
            Assert.That(_pathfinder.From, Is.EqualTo(currentPosition));
            Assert.That(_pathfinder.Destination, Is.EqualTo(goal));

            _object.transform.position = new Vector3(goal.x, goal.y);
            _tick(1);

            Assert.That(_pathfinder.Calls, Is.EqualTo(2));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void UnreachableDestination_IsReleasedAtTheEndOfItsRoute(bool exact)
        {
            float2 endpoint = new float2(CELL, 0);
            float2 goal = new float2(CELL * 4, 0);
            _wall = new GameObject("Wall before the destination");
            _wall.transform.position = new Vector3(CELL * 2, 0);
            _wall.AddComponent<BoxCollider2D>();
            _pathfinder.Route = new[] { float2.zero, endpoint };
            _pathfinder.Endpoint = endpoint;
            _pathfinder.ReachedDestination = false;

            Physics2D.SyncTransforms();
            _agent.SetDestination(goal, approachExactPosition: exact);
            _tick(STEP);
            _tick(1);

            Assert.That(_input.Read().Direction.x, Is.Positive);
            Assert.That(_agent.CanTravelTo(goal), Is.True);

            _object.transform.position = new Vector3(endpoint.x, endpoint.y);
            _tick(STEP);

            Assert.That(_agent.IsHoldingPosition, Is.True);
            Assert.That(_agent.CanTravelTo(goal), Is.False);
            Assert.That(_agent.CanTravelTo(endpoint), Is.True);
        }

        [Test]
        public void FixedStep_WritesTurnInPlaceBeforeDrivingAndClearsInputOnDisable()
        {
            float2 goal = new float2(CELL * 2, 0);

            _pathfinder.Route = new[] { default(float2), goal };
            _object.transform.rotation = Quaternion.Euler(0, 0, 180);
            _agent.SetDestination(goal);
            _tick(STEP);

            ManualDriveInput turning = _input.Read();

            Assert.That(turning.IsModern, Is.True);
            Assert.That(turning.TurnInPlace, Is.True);
            Assert.That(turning.Direction.x, Is.Positive);
            Assert.That(_object.transform.position, Is.EqualTo(Vector3.zero));

            _object.transform.rotation = Quaternion.identity;
            _tick(STEP);

            Assert.That(_input.Read().TurnInPlace, Is.False);

            typeof(AgentNavigationComponent)
                .GetMethod("OnDisable", PRIVATE_INSTANCE)
                .Invoke(_agent, null);

            Assert.That(_input.Read(), Is.EqualTo(default(ManualDriveInput)));
        }

        [Test]
        public void OpenStaircase_HoldsOneHeadingAcrossGridSteps()
        {
            float2 goal = new float2(4, 2) * CELL;
            float2 heading = math.normalize(goal);

            _pathfinder.Route = new[]
            {
                default(float2), new float2(1, 0) * CELL, new float2(2, 1) * CELL,
                new float2(3, 1) * CELL, goal
            };

            _agent.SetDestination(goal);

            for (int i = 0; i < 8; i++)
            {
                float2 position = goal * (i / 8f);
                _object.transform.position = new Vector3(position.x, position.y);
                _tick(STEP);

                float2 actual = math.normalizesafe(_input.Read().Direction);

                Assert.That(math.distance(actual, heading), Is.LessThan(0.0001f));
            }
        }

        [Test]
        public void FixedStep_FollowsRoundedRouteAndTapersInputForTheReachableGoal()
        {
            float2 corner = new float2(CELL * 3, 0);
            float2 goal = new float2(corner.x, CELL * 3);
            float2 position = default;
            float halfCell = CELL * 0.5f;
            bool rounded = false;
            float lastThrottle = 0;

            _wall = new GameObject("Blocked diagonal");
            _wall.transform.position = new Vector3(goal.x, goal.y) * 0.5f;
            _wall.AddComponent<BoxCollider2D>();
            Physics2D.SyncTransforms();

            _pathfinder.Route = new[] { position, corner, goal };
            _agent.SetDestination(goal);
            _tick(STEP);

            float initialThrottle = math.length(_input.Read().Direction);

            _pathfinder.Route = Array.Empty<float2>();
            _agent.SetDestination(goal * 0.5f);

            for (int i = 0; i < 1200; i++)
            {
                _tick(STEP);

                ManualDriveInput input = _input.Read();

                if (input.IsModern == false) break;

                float2 direction = input.Direction;
                float heading = math.degrees(math.atan2(direction.y, direction.x));

                _object.transform.rotation = Quaternion.Euler(0, 0, heading);

                if (input.TurnInPlace) continue;

                lastThrottle = math.length(direction);
                position += direction * (STEP * 5);
                _object.transform.position = new Vector3(position.x, position.y);

                float2 relative = position - corner;

                if (relative.x < -0.001f && relative.y > 0.001f &&
                    relative.y < halfCell)
                {
                    rounded = true;
                    Assert.That(relative.x, Is.GreaterThan(-halfCell));
                }

                bool cutCorner = relative.x < -halfCell && relative.y > halfCell;

                Assert.That(cutCorner, Is.False);
            }

            Assert.That(rounded, Is.True);
            Assert.That(lastThrottle, Is.LessThan(initialThrottle));
            Assert.That(math.distance(position, goal), Is.LessThan(CELL * 0.25f));
            Assert.That(_input.Read(), Is.EqualTo(default(ManualDriveInput)));
            Assert.That(_pathfinder.Calls, Is.GreaterThan(1));
        }
    }
}
