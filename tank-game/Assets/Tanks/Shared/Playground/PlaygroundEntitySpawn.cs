using Tanks.Shared.Entities;
using UnityEngine;

namespace Tanks.Shared.Playground
{
    public sealed class PlaygroundEntitySpawn :
        NetworkBehaviourExtended, IPlaygroundEntitySpawn
    {
        [SerializeField] private SpawnableEntity _prefab;
        [SerializeField] private bool _canRespawn = true;

        public SpawnableEntity Prefab => _prefab;
        public bool CanRespawn => _canRespawn;

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireCube(transform.position, Vector3.one);
        }
#endif
    }
}
