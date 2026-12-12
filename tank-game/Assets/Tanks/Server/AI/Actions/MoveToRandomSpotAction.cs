using System;
using Tanks.Shared.Generation;
using Unity.Behavior;
using Unity.Mathematics;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "MoveToRandomSpot",
        story: "[Agent] moves to a random spot",
        category: "Action/Navigation",
        id: "95fde1e03e6c1a2a80afb49ba9ab365d")]
    public partial class MoveToRandomSpotAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Agent;

        [SerializeReference] public BlackboardVariable<bool> ReuseDestination;

        private float2 _currentDestination;

        protected override Status OnStart()
        {
            if (Agent is null || Agent.Value == false) return Status.Failure;

            if (ReuseDestination?.Value == true &&
                Agent.Value.IsFollowing(_currentDestination, Agent.Value.Travel))
            {
                return Status.Success;
            }

            SetRandomDestination(Agent.Value, out _currentDestination);
            return Status.Success;
        }

        private static void SetRandomDestination(
            AgentNavigationComponent agent, out float2 destination)
        {
            destination = default;

            TilemapGenerated generated = agent.Tilemap is not null
                ? agent.Tilemap.Current.GetValueOrDefault()
                : default;

            int wallWidth = generated.Settings.WallWidth;

            if (wallWidth == 0)
            {
                agent.HoldPosition();
                return;
            }

            Span<float2> route = stackalloc float2[AgentNavigationComponent.WaypointCapacity];

            for (int attempt = 0; attempt < 8; attempt++)
            {
                float2 coords = new float2(
                    UnityEngine.Random.Range(0, generated.Resolution.x),
                    UnityEngine.Random.Range(0, generated.Resolution.y));

                destination = coords * (wallWidth * 2) + wallWidth * 1.5f;

                if (agent.Travel is not null && agent.Travel.Build(
                    agent.Position, destination, route, false, false).NodeCount == 0)
                {
                    continue;
                }

                agent.SetDestination(destination, planner: agent.Travel);
                return;
            }

            agent.HoldPosition();
        }
    }
}
