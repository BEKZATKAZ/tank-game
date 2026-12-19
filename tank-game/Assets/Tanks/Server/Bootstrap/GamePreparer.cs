using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Server.GameModes;
using Tanks.Server.Generation;
using Tanks.Shared;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Generation;
using Tanks.Utils;
using Unity.Collections;
using UnityEngine;

namespace Tanks.Server.Bootstrap
{
    public sealed class GamePreparer :
        NetworkComponent<IGameStartBehaviour>,
        INetworkMessageHandler<PrepareGameRequested>
    {
        public GamePreparer(
            IServerGameModeService gameModes,
            ISessionSettingsService settings,
            ICrateSpawner crateSpawner)
        {
            _gameModes = gameModes;
            _settings = settings;
            _crateSpawner = crateSpawner;
        }

        private readonly IServerGameModeService _gameModes;
        private readonly ISessionSettingsService _settings;
        private readonly ICrateSpawner _crateSpawner;

        public void Handle(PrepareGameRequested message)
        {
            ServerGameModeBase mode = _gameModes.GetActiveMode();
            mode.DespawnPlayers(Behaviour);

            MapGenerationSettings map = _settings.GetSettings().MapGeneration;
            TilemapGenerationSettings settings = GenerateSettings(map.WallWidth);

            using TemporaryArrayResult<GeneratedTile> tiles =
                Behaviour.GenerateTilemap(
                    settings, map.Resolution, out Vector2Int generatedResolution);

            _crateSpawner.Clear();
            _crateSpawner.Spawn(tiles.Value.AsSpan(), settings.Seed);
            Physics2D.SyncTransforms();

            map.Resolution = generatedResolution;
            mode.SpawnPlayers(Behaviour, map);
            Behaviour.WaitForPlayers();
        }

        private static TilemapGenerationSettings GenerateSettings(int wallWidth)
        {
            Span<byte> seedBuffer = stackalloc byte[sizeof(uint)];
            RandomNumberGenerator.Fill(seedBuffer);

            return new TilemapGenerationSettings
            {
                Seed = MemoryMarshal.Read<uint>(seedBuffer),
                TileSpacing = 1,
                WallWidth = wallWidth
            };
        }

        protected override void OnInitialize()
        {
            Behaviour.RegisterMessageHandler(this);
        }
    }
}
