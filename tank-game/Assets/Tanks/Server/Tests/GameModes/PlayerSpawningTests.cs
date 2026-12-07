using NSubstitute;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Bootstrap;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.Tests.GameModes
{
    public sealed class PlayerSpawningTests
    {
        [Test]
        public void Deathmatch_SpawnsInClientOrderAtFarthestAvailableCells()
        {
            MapGenerationSettings map = CreateMap(6, 4);
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(GameModeType.Deathmatch, map);

            ulong[] clientIds = { 8, 3, 5, 1 };

            foreach (ulong clientId in clientIds)
            {
                context.AddClient(clientId);
            }

            List<float2> available = Cells(map);
            List<(ulong ClientId, float2 Position)> spawns = Spawn(context);

            Assert.That(spawns.Select(spawn => spawn.ClientId),
                Is.EqualTo(clientIds));

            List<float2> used = new List<float2>();

            foreach ((ulong _, float2 position) in spawns)
            {
                if (used.Count > 0) AssertFarthest(position, available, used);

                Assert.That(available.Remove(position), Is.True);
                used.Add(position);
            }
        }

        [Test]
        public void Teams_SpreadsAnchorsThenPlacesTeammatesInPasses()
        {
            MapGenerationSettings map = CreateMap(6, 4);
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(GameModeType.Teams, map);

            context.AddClient(4, teamIndex: 20);
            context.AddClient(1, teamIndex: 10);
            context.AddClient(6, teamIndex: 30);
            context.AddClient(2, teamIndex: 10);
            context.AddClient(5, teamIndex: 20);
            context.AddClient(3, teamIndex: 10);

            List<float2> available = Cells(map);
            List<(ulong ClientId, float2 Position)> spawns = Spawn(context);

            Assert.That(spawns.Select(spawn => spawn.ClientId),
                Is.EqualTo(new ulong[] { 1, 4, 6, 2, 5, 3 }));

            List<float2> anchors = new List<float2>();

            foreach ((ulong _, float2 position) in spawns.Take(3))
            {
                if (anchors.Count > 0) AssertFarthest(position, available, anchors);

                Assert.That(available.Remove(position), Is.True);
                anchors.Add(position);
            }

            int[] anchorIndices = { 0, 1, 0 };

            for (int i = 0; i < anchorIndices.Length; i++)
            {
                float2 anchor = anchors[anchorIndices[i]];
                float2 position = spawns[anchors.Count + i].Position;
                float nearest = available.Min(cell => math.lengthsq(cell - anchor));

                Assert.That(math.lengthsq(position - anchor), Is.EqualTo(nearest));
                Assert.That(available.Remove(position), Is.True);
            }
        }

        [TestCase(GameModeType.Teams, false)]
        [TestCase(GameModeType.Deathmatch, false)]
        [TestCase(GameModeType.Teams, true)]
        [TestCase(GameModeType.Deathmatch, true)]
        public void Spawn_UsesInteriorFallbackOrSkipsWhenBlocked(
            GameModeType mode, bool blockInterior)
        {
            MapGenerationSettings map = CreateMap(3, 3);
            using ServerGameModeTestContext context =
                new ServerGameModeTestContext(mode, map);

            context.AddClient(1, teamIndex: 1);
            context.AddClient(2, teamIndex: 2);

            List<float2> cells = Cells(map);
            float2 interior = cells[cells.Count / 2];
            GameObject obstacles = new GameObject("Spawn blockers");

            try
            {
                foreach (float2 cell in cells)
                {
                    if (blockInterior == false && cell.Equals(interior)) continue;

                    BoxCollider2D blocker = obstacles.AddComponent<BoxCollider2D>();
                    blocker.offset = cell;
                }

                Physics2D.SyncTransforms();

                List<(ulong ClientId, float2 Position)> spawns = Spawn(context);

                if (blockInterior)
                {
                    Assert.That(spawns, Is.Empty);
                    return;
                }

                Assert.That(spawns, Is.EqualTo(new[] { (1ul, interior) }));
            }
            finally
            {
                Object.DestroyImmediate(obstacles);
            }
        }

        private static List<(ulong ClientId, float2 Position)> Spawn(
            ServerGameModeTestContext context)
        {
            IGameStartBehaviour bootstrap = Substitute.For<IGameStartBehaviour>();
            List<(ulong, float2)> spawns = new List<(ulong, float2)>();

            bootstrap.When(game => game.SpawnPlayer(
                    Arg.Any<ulong>(), Arg.Any<float2>()))
                .Do(call => spawns.Add((call.Arg<ulong>(), call.Arg<float2>())));

            MapGenerationSettings map = context.Settings.MapGeneration;

            context.ActiveMode.SpawnPlayers(bootstrap, map);
            return spawns;
        }

        private static void AssertFarthest(
            float2 chosen, List<float2> available, List<float2> used)
        {
            float expected = available.Max(cell =>
                used.Min(position => math.lengthsq(cell - position)));

            float actual = used.Min(position => math.lengthsq(chosen - position));

            Assert.That(actual, Is.EqualTo(expected));
        }

        private static MapGenerationSettings CreateMap(int columns, int rows)
        {
            return new MapGenerationSettings
            {
                Resolution = new Vector2Int(columns, rows),
                WallWidth = 6
            };
        }

        private static List<float2> Cells(MapGenerationSettings map)
        {
            List<float2> cells = new List<float2>();
            float margin = map.WallWidth * 1.5f;
            float step = map.WallWidth * 2;

            for (int y = 0; y < map.Resolution.y; y++)
            {
                bool top = y == map.Resolution.y - 1 && y > 0;
                bool sideRow = y > 0 && top == false;
                float worldY = top
                    ? map.Resolution.y * step - margin
                    : margin + y * step;

                for (int x = 0; x < map.Resolution.x; x++)
                {
                    bool right = sideRow && x == map.Resolution.x - 1 && x > 0;
                    float worldX = right
                        ? map.Resolution.x * step - margin
                        : margin + x * step;

                    cells.Add(new float2(worldX, worldY));
                }
            }

            return cells;
        }
    }
}
