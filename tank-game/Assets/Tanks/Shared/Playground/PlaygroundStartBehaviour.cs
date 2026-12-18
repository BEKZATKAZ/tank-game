using NaughtyAttributes;
using System;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Tilemaps;
using VContainer;
using VContainer.Unity;

namespace Tanks.Shared.Playground
{
    public struct PlaygroundStartedFromServer { }

    [Serializable]
    public struct PlaygroundObjectToSpawn
    {
        public NetworkObject Prefab;
        public Transform SpawnPoint;
    }

    public sealed class PlaygroundStartBehaviour :
        NetworkBehaviourExtended, IPlaygroundStartBehaviour, IMessageSender
    {
        [SerializeField, Required] private Tilemap _wallTilemap;
        [SerializeField] private PlaygroundObjectToSpawn _playerSpawn;

        [Inject] private readonly IObjectResolver _container;
        [Inject] private readonly IMessageBus _bus;

        protected override void OnInitialize()
        {
            NetworkManager.OnClientConnectedCallback += OnClientConnected;
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (NetworkManager) NetworkManager.OnClientConnectedCallback -= OnClientConnected;
        }

        public void OnClientConnected(ulong clientId)
        {
            if (IsServer == false) return;
            if (clientId == 0) return; // Discard host

            NetworkObject player = Instantiate(
                _playerSpawn.Prefab, 
                _playerSpawn.SpawnPoint.position,
                _playerSpawn.SpawnPoint.rotation);

            _container.InjectGameObject(player.gameObject);
            player.SpawnAsPlayerObject(clientId, destroyWithScene: true);

            StartPlaygroundEveryoneRpc();
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        public void StartPlaygroundEveryoneRpc()
        {
            _bus.Publish(new TilemapGenerated
            {
                Bounds = new Bounds(new Vector2(77.5f, 48), new Vector2(155, 96)),
                WallTilemap = _wallTilemap,
                Settings = new TilemapGenerationSettings
                {
                    Seed = 1,
                    WallWidth = 4
                }
            }, this);

            EmitMessage(new PlaygroundStartedFromServer());
            _bus.Publish(new PlaygroundStartedFromServer(), this);
        }
    }
}
