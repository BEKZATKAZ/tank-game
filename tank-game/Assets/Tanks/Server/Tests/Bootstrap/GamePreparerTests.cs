using NSubstitute;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Server.Bootstrap;
using Tanks.Server.GameModes;
using Tanks.Server.Tests.GameModes;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Generation;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Tests.Bootstrap
{
    public sealed class GamePreparerTests
    {
        private static MapGenerationSettings Map => new MapGenerationSettings
        {
            Resolution = new Vector2Int(1, 2),
            WallWidth = 6
        };

        [TestCase(false)]
        [TestCase(true)]
        public void Handle_SpawnsOnGeneratedMapAfterPhysicsSyncBeforeReadiness(bool pooled)
        {
            MapGenerationSettings map = Map;
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(GameModeType.Deathmatch, map);

            IGameStartBehaviour bootstrap = Substitute.For<IGameStartBehaviour>();
            List<string> calls = new List<string>();
            GameObject crate = new GameObject("Spawn blocker");
            Vector2Int generatedResolution =
                new Vector2Int(map.Resolution.y, map.Resolution.x);
            float2 blocked = new float2(map.WallWidth * 1.5f);
            float2 available = blocked + new float2(map.WallWidth * 2, 0);

            try
            {
                crate.transform.position = new Vector3(-999, -999);
                if (pooled) crate.AddComponent<BoxCollider2D>();
                Physics2D.SyncTransforms();

                TestCrateSpawner crates = new TestCrateSpawner(
                    onClear: () => calls.Add("clear crates"),
                    onSpawn: () =>
                    {
                        calls.Add("spawn crates");
                        if (pooled == false) crate.AddComponent<BoxCollider2D>();

                        crate.transform.position = new Vector3(blocked.x, blocked.y);
                    });

                bootstrap.When(game => game.DespawnAllPlayers())
                    .Do(_ => calls.Add("despawn"));

                bootstrap.GenerateTilemap(
                        Arg.Is<TilemapGenerationSettings>(value =>
                            value.WallWidth == map.WallWidth),
                        map.Resolution,
                        out Arg.Any<Vector2Int>())
                    .Returns(call =>
                    {
                        call[2] = generatedResolution;
                        calls.Add("generate map");
                        return default;
                    });

                bootstrap.When(game => game.SpawnPlayer(1, available))
                    .Do(_ => calls.Add("spawn player"));

                bootstrap.When(game => game.WaitForPlayers())
                    .Do(_ => calls.Add("wait for players"));

                context.AddClient(1);
                GamePreparer preparer = new GamePreparer(
                    context.Modes, context.Sessions, crates);

                preparer.Initialize(bootstrap);
                preparer.Handle(new PrepareGameRequested());

                Assert.That(calls, Is.EqualTo(new[]
                {
                    "despawn", "generate map", "clear crates", "spawn crates",
                    "spawn player", "wait for players"
                }));

                bootstrap.Received(1).SpawnPlayer(
                    Arg.Any<ulong>(), Arg.Any<float2>());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(crate);
            }
        }

        [Test]
        public void Handle_WithoutActiveModeLeavesRoundUntouched()
        {
            ISessionSettingsService sessions =
                Substitute.For<ISessionSettingsService>();
            IGameStartBehaviour bootstrap = Substitute.For<IGameStartBehaviour>();
            TestCrateSpawner crates = new TestCrateSpawner(
                onClear: () => Assert.Fail("Cleared crates"),
                onSpawn: () => Assert.Fail("Spawned crates"));

            GamePreparer preparer = new GamePreparer(
                new ServerGameModeService(), sessions, crates);

            preparer.Initialize(bootstrap);
            bootstrap.ClearReceivedCalls();

            Assert.Throws<InvalidOperationException>(
                () => preparer.Handle(new PrepareGameRequested()));

            Assert.That(bootstrap.ReceivedCalls(), Is.Empty);
        }
    }
}
