using System;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI.Navigation
{
    public sealed partial class AStarPathfindingService : IPathfindingService
    {
        public AStarPathfindingService(INavigationGridService grid)
        {
            _grid = grid;
        }

        private const int CARDINAL_COST = 10;
        private const int DIAGONAL_COST = 14;
        private const int NO_PARENT = -1;
        private const int CLOSED = -1;
        private const int NODE_SIZE = NavigationGridService.NODE_SIZE;

        private readonly INavigationGridService _grid;

        private uint[] _visited;
        private int[] _parents;
        private int[] _costs;
        private int[] _priorities;
        private uint _searchId;
        private Rect? _allowed;
        private float _clearance;

        public PathResult BuildPath(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool allowPartial = false,
            Rect? allowed = null)
        {
            return Search(from, destination, waypoints, allowPartial, allowed, null);
        }

        public PathResult FindNearestInArea(
            float2 from, Rect area, Span<float2> waypoints, float clearance = 0)
        {
            return Search(from, area.center, waypoints, true, null, area, clearance);
        }

        private PathResult Search(
            float2 from,
            float2 destination,
            Span<float2> waypoints,
            bool allowPartial,
            Rect? allowed,
            Rect? goalArea,
            float clearance = 0)
        {
            _allowed = allowed;
            _clearance = clearance;
            int2 resolution = _grid.GridResolution;
            float2 origin = _grid.GridOrigin;
            float2 startCell = math.floor((from - origin) / NODE_SIZE);
            if (GridPath.IsInside(startCell, resolution) == false ||
                math.all(math.isfinite(destination)) == false)
            {
                return default;
            }

            int2 start = (int2)startCell;
            if (_grid.GetNodeAt(start).Availability != NodeAvailability.Free) return default;

            float2 goal = (destination - origin) / NODE_SIZE;
            int2? end = goalArea.HasValue
                ? null
                : (int2)math.clamp(math.floor(goal), 0, (float2)resolution - 1);

            BeginSearch(resolution.x * resolution.y);

            int startIndex = start.y * resolution.x + start.x;
            int endIndex = end is int2 cellEnd ? cellEnd.y * resolution.x + cellEnd.x : -1;
            int closest = startIndex;
            float bestDistance = float.PositiveInfinity;

            Visit(start, startIndex, NO_PARENT, 0, end);

            while (_openCount > 0)
            {
                int current = Pop();

                int2 cell = new int2(current % resolution.x, current / resolution.x);

                float2 center = GridPath.Center(origin, cell);
                bool inGoalArea = goalArea is Rect area && area.Contains(center) &&
                    (current != startIndex || HasClearance(center));

                if (current == endIndex || inGoalArea)
                {
                    return GridPath.Write(current, resolution.x, origin, _parents,
                        waypoints, allowPartial);
                }

                float distance = math.distancesq((float2)cell + 0.5f, goal);

                if (distance < bestDistance ||
                    (distance == bestDistance && _costs[current] < _costs[closest]))
                {
                    closest = current;
                    bestDistance = distance;
                }

                float2 edgeStart = current == startIndex ? from : center;

                // An agent already against a wall still needs a way to move away.
                bool sweep = _clearance > 0 &&
                    (current != startIndex || HasClearance(edgeStart));

                VisitNeighbors(current, cell, resolution, end, edgeStart, sweep);
            }

            return goalArea.HasValue ? default : GridPath.Write(
                closest, resolution.x, origin, _parents, waypoints, allowPartial,
                reachedDestination: false);
        }

        private void BeginSearch(int capacity)
        {
            if (_visited == null || _visited.Length < capacity)
            {
                _visited = new uint[capacity];
                _parents = new int[capacity];
                _costs = new int[capacity];
                _priorities = new int[capacity];
                _heap = new int[capacity];
                _heapIndices = new int[capacity];
            }

            _openCount = 0;
            _searchId = unchecked(_searchId + 1);

            if (_searchId == 0)
            {
                Array.Clear(_visited, 0, _visited.Length);
                _searchId = 1;
            }
        }

        private static readonly int2[] OFFSETS =
        {
            new int2(1, 0), new int2(-1, 0), new int2(0, 1), new int2(0, -1),
            new int2(1, 1), new int2(-1, 1), new int2(1, -1), new int2(-1, -1)
        };

        private void VisitNeighbors(
            int current,
            int2 position,
            int2 resolution,
            int2? end,
            float2 edgeStart,
            bool sweep)
        {
            foreach (int2 offset in OFFSETS)
            {
                int2 next = position + offset;
                if (GridPath.IsInside(next, resolution) == false || IsFree(next) == false) continue;

                bool diagonal = offset.x != 0 && offset.y != 0;
                if (diagonal && (IsFree(new int2(next.x, position.y)) == false ||
                    IsFree(new int2(position.x, next.y)) == false)) continue;

                if (_clearance > 0 && CanTraverse(edgeStart, next, sweep) == false)
                {
                    continue;
                }

                int index = next.y * resolution.x + next.x;
                int cost = _costs[current] + (diagonal ? DIAGONAL_COST : CARDINAL_COST);
                Visit(next, index, current, cost, end);
            }
        }

        private void Visit(int2 position, int node, int current, int cost, int2? end)
        {
            bool seen = _visited[node] == _searchId;

            if (seen && (_heapIndices[node] == CLOSED || cost >= _costs[node]))
                return;

            _parents[node] = current;
            _costs[node] = cost;
            _priorities[node] = cost + Heuristic(position, end);

            if (seen)
            {
                SiftUp(node, _heapIndices[node]);
                return;
            }

            _visited[node] = _searchId;
            Push(node);
        }

        private bool IsFree(int2 position)
        {
            float2 center = GridPath.Center(_grid.GridOrigin, position);

            return (_allowed is not Rect area || area.Contains(center)) &&
                _grid.GetNodeAt(position).Availability == NodeAvailability.Free;
        }

        private bool CanTraverse(float2 from, int2 next, bool sweep)
        {
            float2 center = GridPath.Center(_grid.GridOrigin, next);
            float2 offset = center - from;
            float distance = math.length(offset);

            if (sweep == false || distance == 0) return HasClearance(center);

            RaycastHit2D hit = Physics2D.CircleCast(
                from, _clearance, offset / distance, distance, layerMask: 1);

            return hit.collider == null;
        }

        private bool HasClearance(float2 position)
        {
            return _clearance <= 0 ||
                Physics2D.OverlapCircle(position, _clearance, layerMask: 1) == null;
        }

        private static int Heuristic(int2 position, int2? end)
        {
            if (end is not int2 goal) return 0;

            int2 delta = math.abs(goal - position);
            int diagonal = math.min(delta.x, delta.y);
            int cardinal = math.max(delta.x, delta.y) - diagonal;

            return diagonal * DIAGONAL_COST + cardinal * CARDINAL_COST;
        }
    }
}
