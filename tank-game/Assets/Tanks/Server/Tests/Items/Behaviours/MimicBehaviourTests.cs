using NSubstitute;
using NUnit.Framework;
using System.Collections.Generic;
using Tanks.Server.Entities;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Data.ActiveDetails;
using Tanks.Shared.Teams;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class MimicBehaviourTests
    {
        private readonly List<GameObject> _blockers = new List<GameObject>();
        private readonly float2 _origin = new float2(1000, 1000);
        private IEntitySpawner _spawner;
        private ICurrentTilemapService _tilemap;
        private IEntityBehaviour _ownerEntity;
        private SpawnableEntity _prefab;
        private MimicBehaviour _behaviour;
        private float2 _ownerPosition;
        private Vector2 _hullHalfSize;
        private int _wallWidth;
        private Bounds _bounds;

        [SetUp]
        public void SetUp()
        {
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            ITransform ownerTransform = Substitute.For<ITransform>();
            IItemConfig config = Substitute.For<IItemConfig>();
            ITeamBehaviourService teams = Substitute.For<ITeamBehaviourService>();
            IItemDatabase items = Substitute.For<IItemDatabase>();
            _spawner = Substitute.For<IEntitySpawner>();
            _tilemap = Substitute.For<ICurrentTilemapService>();
            _ownerEntity = Substitute.For<IEntityBehaviour>();

            DeployableItemDetails details = AssetDatabase
                .LoadAssetAtPath<DeployableItemDetails>(
                    "Assets/Tanks/ScriptableObjects/Items/" +
                    "ActiveDetails/MimicDeployable.asset");

            _prefab = details.Prefab;
            BoxCollider2D hull = _prefab.GetComponent<BoxCollider2D>();
            _hullHalfSize = hull.size * 0.5f + Vector2.one * hull.edgeRadius;
            float halfExtent = Mathf.Max(_hullHalfSize.x, _hullHalfSize.y);
            _wallWidth = Mathf.CeilToInt(halfExtent) + 1;
            _ownerPosition = MazeCenter(0, 0);
            int2 resolution = new int2(3, 2);
            Vector2 mapSize = (float2)(resolution * 2 + 1) * _wallWidth;
            _bounds = new Bounds((Vector2)_origin + mapSize * 0.5f, mapSize);

            owner.Entity.Returns(_ownerEntity);
            owner.Transform.Returns(ownerTransform);
            owner.GetBehaviour<IItemOwnerBehaviour>()
                .Returns((IItemOwnerBehaviour)null);

            owner.GetBehaviour<ITeamParticipantBehaviour>()
                .Returns((ITeamParticipantBehaviour)null);

            ownerTransform.WorldPosition.Returns(_ownerPosition);
            config.ActiveConfig.Returns(new ActiveItemConfig(1, details));
            _tilemap.Current.Returns(new TilemapGenerated
            {
                Bounds = _bounds,
                Resolution = resolution,
                Settings = new TilemapGenerationSettings { WallWidth = _wallWidth }
            });

            _behaviour = new MimicBehaviour(_spawner, teams, items, _tilemap);
            _behaviour.Initialize(owner, config);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject blocker in _blockers)
            {
                Object.DestroyImmediate(blocker);
            }

            _blockers.Clear();
        }

        [Test]
        public void Use_SpawnsAtFarthestClearMazeCenter()
        {
            _behaviour.OnActiveUse();

            AssertSpawnedAt(MazeCenter(2, 1));
        }

        [TestCase("Default")]
        [TestCase("Entity")]
        [TestCase("Deployed Entity")]
        public void Use_SkipsCentersWhereOnlyTheHullOverlaps(string blockerLayer)
        {
            float2 farthest = MazeCenter(2, 1);
            float2 blockerOffset = new float2(_hullHalfSize.x * 0.5f, 0);
            float2 blockerPosition = farthest + blockerOffset;
            float blockerSize = _hullHalfSize.x * 0.25f;

            AddBlocker(blockerPosition, Vector2.one * blockerSize, blockerLayer);
            _behaviour.OnActiveUse();

            AssertSpawnedAt(MazeCenter(2, 0));
        }

        [Test]
        public void Use_SpawnsAtOwnerWhenEveryCenterIsBlocked()
        {
            AddBlocker(_bounds.center, _bounds.size, "Default");
            _behaviour.OnActiveUse();

            AssertSpawnedAt(_ownerPosition);
        }

        [Test]
        public void Use_SpawnsAtOwnerWhenMapIsUnavailable()
        {
            _tilemap.Current.Returns((TilemapGenerated?)null);
            _behaviour.OnActiveUse();

            AssertSpawnedAt(_ownerPosition);
        }

        [Test]
        public void Use_SearchesBoundedGridWhenMapHasNoMazeResolution()
        {
            Vector2 upperCorner = _bounds.max;
            float2 farthest = (float2)upperCorner - 0.5f -
                math.ceil((float2)_hullHalfSize - 0.5f);

            _tilemap.Current.Returns(new TilemapGenerated { Bounds = _bounds });
            _behaviour.OnActiveUse();

            AssertSpawnedAt(farthest);
        }

        private void AssertSpawnedAt(float2 expected)
        {
            _spawner.Received(1).Spawn(_prefab, _ownerEntity, expected);
        }

        private float2 MazeCenter(int x, int y)
        {
            return _origin + (new float2(x, y) * 2 + 1.5f) * _wallWidth;
        }

        private void AddBlocker(Vector2 position, Vector2 size, string layer)
        {
            GameObject blocker = new GameObject("Mimic spawn blocker");

            _blockers.Add(blocker);
            blocker.layer = LayerMask.NameToLayer(layer);
            blocker.transform.position = position;
            blocker.AddComponent<BoxCollider2D>().size = size;
        }
    }
}
