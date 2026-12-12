using Tanks.Shared.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI
{
    public static class TargetPerception
    {
        public static bool IsAvailable(Transform target)
        {

            if (target == false || target.gameObject.activeInHierarchy == false)
            {
                return false;
            }

            Vector3 position = target.position;
            return position.x >= 0 && position.y >= 0;
        }

        public static bool CanSee(GameObject agent, Transform target)
        {
            float2 origin = ((float3)agent.transform.position).xy;
            float2 direction = math.normalizesafe(((float3)target.position).xy - origin);
            int layer = agent.layer;

            try
            {
                agent.layer = 2;
                RaycastHit2D hit = Physics2D.Raycast(origin, direction, 30);
                return hit && hit.collider.gameObject == target.gameObject;
            }
            finally
            {
                agent.layer = layer;
            }
        }
    }
}
