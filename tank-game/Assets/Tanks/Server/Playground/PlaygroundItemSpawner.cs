using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Server.Playground
{
    [RequireComponent(typeof(BoxCollider2D))]
    public sealed class PlaygroundItemSpawner : MonoBehaviour
    {
        [SerializeField] private string _targetItemId;

        [Inject] private readonly IPickupSpawnBehaviour _spawner;

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.TryGetComponent(out NetworkObject obj) == false) return;
            if (obj.IsPlayerObject == false) return;

            _spawner.SpawnEveryoneRpc(new PickupSpawned
            {
                ItemId = new ItemIdentifier(_targetItemId),
                WorldPosition = ((float3)transform.position).xy
            });

            Destroy(gameObject);
        }
    }
}
