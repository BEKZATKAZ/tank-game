using Unity.Mathematics;

namespace Tanks.Server.AI.Navigation
{
    public readonly struct PathResult
    {
        public PathResult(
            int nodeCount,
            bool hasMoreNodes = false,
            float2? endpoint = null,
            bool reachedDestination = true)
        {
            NodeCount = nodeCount;
            HasMoreNodes = hasMoreNodes;
            Endpoint = endpoint;
            ReachedDestination = reachedDestination;
        }

        public bool ReachedDestination { get; }
        public int NodeCount { get; }
        public bool HasMoreNodes { get; }
        public float2? Endpoint { get; }
    }
}
