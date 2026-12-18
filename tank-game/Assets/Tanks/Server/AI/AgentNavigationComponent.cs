using System;
using Tanks.Server.AI.Navigation;
using Tanks.Shared.Generation;
using Tanks.Shared.Input;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Unity.Mathematics;
using Unity.Netcode.Components;
using UnityEngine;
using VContainer;

namespace Tanks.Server.AI
{
    [RequireComponent(typeof(AgentInputProviderComponent), typeof(NetworkTransform))]
    public sealed class AgentNavigationComponent : MonoBehaviour
    {
        public const int WaypointCapacity = AgentRoutePlanner.WaypointCapacity + 1;
        private const float MIN_REPATH_INTERVAL = 0.5f;
        private const float MAX_REPATH_INTERVAL = 1;

        private readonly NavMeshMotion _motion = new NavMeshMotion(WaypointCapacity);

        private IAgentRoutePlanner _defaultPlanner;
        private IAgentRoutePlanner _planner;
        private PathResult _currentRoute;
        private float2 _unreachable;
        private float _unreachableUntil;

        private IInputWriterComponent<ManualDriveInput> _input;
        private Unity.Mathematics.Random _repathRandom;
        private float2 _destination;
        private float2 _lastPosition;

        private float _repathRemaining;
        private bool _hasDestination;
        private bool _driving;
        private bool _needsPath;
        private bool _approachExactPosition;

        public ICurrentTilemapService Tilemap { get; private set; }
        public BotRoutePolicy Escape { get; private set; }
        public BotRoutePolicy Travel { get; private set; }
        public BotPickupSelector Pickups { get; private set; }
        public BotCombat Combat { get; } = new BotCombat();

        public float2 Position => ((float3)transform.position).xy;
        public bool IsHoldingPosition => _hasDestination == false;

        [Inject]
        public void Construct(AgentRoutePlanner planner)
        {
            _defaultPlanner = planner;
        }

        public bool IsFollowing(float2 destination, IAgentRoutePlanner planner)
        {
            return _hasDestination && _planner == planner &&
                math.all(_destination == destination) && _currentRoute.NodeCount > 0 &&
                _motion.HasRoute;
        }

        public bool CanTravelTo(float2 destination)
        {
            return (Travel is null || Travel.AllowsPosition(destination)) &&
                (Time.time >= _unreachableUntil || math.any(destination != _unreachable));
        }

        public void HoldPosition()
        {
            _hasDestination = false;
            _driving = false;
            _currentRoute = default;
            _repathRemaining = 0;
            _input?.Write(default);
        }

        public void Teleport(Transform point)
        {
            GetComponent<NetworkTransform>()
                .Teleport(point.position, point.rotation, transform.localScale);
        }

        public void SetDestination(Transform point)
        {
            SetDestination(((float3)point.position).xy);
        }

        public void SetDestination(
            float2 destination,
            bool approachExactPosition = false,
            IAgentRoutePlanner planner = null)
        {
            if (math.all(math.isfinite(destination)) == false) return;

            planner ??= _defaultPlanner;
            if (_planner != planner)
            {
                HoldPosition();
                _planner = planner;
            }

            if (_hasDestination && math.all(destination == _destination) &&
                _approachExactPosition == approachExactPosition) return;

            _approachExactPosition = approachExactPosition;
            _needsPath = true;
            _destination = destination;
            _hasDestination = true;
        }

        public void Initialize(
            BotRoutePolicy travel,
            BotRoutePolicy escape,
            ICurrentTilemapService tilemap,
            IPickupSpawnBehaviour pickups,
            IItemDatabase items)
        {
            Travel = travel;
            Escape = escape;
            Tilemap = tilemap;
            Pickups = new BotPickupSelector(pickups, items);
        }

        private void Awake()
        {
            _input = GetComponent<AgentInputProviderComponent>();
            _repathRandom = new Unity.Mathematics.Random(
                math.hash(new int2(GetEntityId().GetHashCode(), 0)) | 1u);
        }

        private void FixedUpdate() => Tick(Time.fixedDeltaTime);

        private void OnDisable() => _input?.Write(default);

        private void Tick(float deltaTime)
        {
            if (_input is null || _planner is null) return;
            if (_hasDestination == false)
            {
                _input.Write(default);
                return;
            }

            float2 position = Position;
            ValidateRoute(position);
            CheckDestination(position, deltaTime);

            ManualDriveInput input = _currentRoute.NodeCount == 0
                ? default
                : _motion.GetDriveInput(position, ((float3)transform.right).xy);

            if (_currentRoute.NodeCount > 0 && _currentRoute.ReachedDestination == false &&
                _needsPath == false && _motion.HasRoute == false)
            {
                MarkDestinationUnreachable();
                HoldPosition();
                return;
            }

            _driving = input.IsModern && input.TurnInPlace == false;
            _input.Write(input);
        }

        private void CheckDestination(float2 position, float deltaTime)
        {
            _repathRemaining -= deltaTime;

            if (_repathRemaining > 0) return;

            _repathRemaining = _repathRandom.NextFloat(
                MIN_REPATH_INTERVAL,
                MAX_REPATH_INTERVAL);

            bool stalled = _driving &&
                math.distancesq(position, _lastPosition) < 0.01f;

            _lastPosition = position;

            if (_needsPath == false && stalled == false) return;

            Span<float2> path = stackalloc float2[WaypointCapacity];

            PathResult result = _planner.Build(
                position, _destination, path, _approachExactPosition, stalled);

            _needsPath = result.NodeCount == 0 || result.HasMoreNodes;
            if (result.NodeCount == 0)
            {
                MarkDestinationUnreachable();
                return;
            }

            ReadOnlySpan<float2> route = path.Slice(0, result.NodeCount);
            bool valid = _planner.IsValid(position, route, result.Endpoint);
            _needsPath |= valid == false;
            if (valid == false) return;

            _currentRoute = result;
            _motion.SetPath(position, route);
        }

        private void MarkDestinationUnreachable()
        {
            _unreachable = _destination;
            _unreachableUntil = Time.time + MAX_REPATH_INTERVAL;
        }

        private void ValidateRoute(float2 position)
        {
            if (_currentRoute.NodeCount == 0) return;

            Span<float2> route = stackalloc float2[_motion.MaximumRoutePoints];
            int count = _motion.CopyRemainingRoutePoints(route);
            if (_planner.IsValid(position, route.Slice(0, count), _currentRoute.Endpoint))
                return;

            _currentRoute = default;
            _needsPath = true;
            _repathRemaining = 0;
        }
    }
}
