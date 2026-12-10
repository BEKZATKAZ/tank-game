using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using Tanks.Client.GameModes.DangerZone;
using Tanks.Client.Items;
using Tanks.Client.Player;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Generation;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles;
using Tanks.UI.Gameplay.Minimap;
using Tanks.Utils;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed partial class MinimapViewModelTests
    {
        private const float TEST_PULSE_DURATION = 2;

        private readonly TeamId _firstTeam = new TeamId(1);
        private readonly TeamId _secondTeam = new TeamId(2);
        private readonly List<IEntityBehaviour> _roster =
            new List<IEntityBehaviour>();

        private GameObject _grid;
        private Tile _wall;
        private TilemapGenerated _map;
        private MessageBus _bus;
        private CurrentTilemapService _tilemap;
        private Team _localTeam;
        private ISessionSettingsService _settings;
        private IPickupSpawnBehaviour _pickupSpawner;
        private IClientItemDatabase _itemDatabase;
        private MinimapViewModel _viewModel;

        [SetUp]
        public void SetUp()
        {
            _roster.Clear();
            _activeProjectiles.Clear();
            _grid = new GameObject("Minimap Grid", typeof(Grid));
            GameObject walls = new GameObject("Walls", typeof(Tilemap));
            Tilemap tilemap = walls.GetComponent<Tilemap>();
            _wall = ScriptableObject.CreateInstance<Tile>();

            walls.transform.SetParent(_grid.transform, false);
            tilemap.SetTile(Vector3Int.zero, _wall);

            _map = new TilemapGenerated
            {
                Bounds = new Bounds(new Vector3(4, 2), new Vector3(8, 4)),
                WallTilemap = tilemap
            };

            ISpectatorTargetProvider players =
                Substitute.For<ISpectatorTargetProvider>();
            ITeamBehaviourService teams = Substitute.For<ITeamBehaviourService>();
            _settings =
                Substitute.For<ISessionSettingsService>();
            IProjectilePoolService pool = Substitute.For<IProjectilePoolService>();
            _pickupSpawner = Substitute.For<IPickupSpawnBehaviour>();
            _itemDatabase = Substitute.For<IClientItemDatabase>();
            _localTeam = new Team(_firstTeam);

            players.GetTargets().Returns(_roster);
            teams.GetAllTeams().Returns(new[] { _localTeam });
            pool.GetActiveProjectiles().Returns(_activeProjectiles);
            _settings.GetSettings().Returns((ISessionSettings)null);
            _pickupSpawner.GetActivePickups().Returns(System.Array.Empty<IPickupBehaviour>());

            _bus = new MessageBus();
            _tilemap = new CurrentTilemapService(_bus);
            _viewModel = new MinimapViewModel(
                _bus, _tilemap, players, teams, _settings, pool, _pickupSpawner,
                _itemDatabase, Substitute.For<ICurrentDangerZoneService>());

            _tilemap.Subscribe();
            _bus.Publish(_map, null);
        }

        [TearDown]
        public void TearDown()
        {
            _viewModel.Dispose();
            _tilemap.Dispose();
            Object.DestroyImmediate(_grid);
            Object.DestroyImmediate(_wall);
        }

        [Test]
        public void ProjectsWallsAndTurretMarkersWithTheSameAspectRatio()
        {
            AddTank(new float2(2, 3), _firstTeam, true);
            IEntityBehaviour teammate = AddTank(new float2(9, 2), _firstTeam);
            AddTank(new float2(7, 2), _secondTeam);

            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            _viewModel.Tick(0);

            Assert.AreEqual(new Rect(0, 25, 100, 50),
                _viewModel.Map.Fit(new Rect(0, 0, 100, 100)));
            Rect wall = _viewModel.Map.Walls[0];

            Assert.AreEqual(new Rect(0, 0.75f, 0.125f, 0.25f), wall);
            Assert.AreEqual(1, _viewModel.Tanks.Count);
            Assert.AreEqual((new Vector2(0.25f, 0.25f), new Vector2(0, -1),
                    MinimapAffiliation.Local),
                _viewModel.Tanks[0]);
            Assert.IsEmpty(_viewModel.Pulses);

            teammate.Transform.WorldPosition = new float2(6, 1);
            _viewModel.Tick(0);

            Assert.AreEqual((new Vector2(0.75f, 0.75f), new Vector2(0, -1),
                    MinimapAffiliation.Teammate),
                _viewModel.Tanks[0]);
        }

        [Test]
        public void EliminationKeepsTeammatesAndExistingEnemyPulses()
        {
            IEntityBehaviour first = AddTank(new float2(1, 2), _firstTeam, true);
            IEntityBehaviour ally = AddTank(new float2(2, 2), _firstTeam);
            IEntityBehaviour opponent = AddTank(new float2(7, 2), _secondTeam);

            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            Fire(first);
            Fire(ally);
            Fire(opponent);
            _viewModel.Tick(0);

            Assert.AreEqual(2, _viewModel.Tanks.Count);
            Assert.AreEqual(new Vector2(0.875f, 0.5f),
                _viewModel.Pulses[0].Position);

            Assert.AreEqual(1, _viewModel.Pulses.Count);

            _roster.Remove(first);
            _viewModel.Tick(0);

            Assert.AreEqual(1, _viewModel.Tanks.Count);
            Assert.AreEqual(MinimapAffiliation.Teammate, _viewModel.Tanks[0].Affiliation);
            Assert.AreEqual(new Vector2(0.25f, 0.5f), _viewModel.Tanks[0].Position);
            Assert.AreEqual(1, _viewModel.Pulses.Count);
        }

        [Test]
        public void PlaygroundPulseSnapshotsPositionAndExpiresAfterLatestShot()
        {
            AddTank(new float2(1, 2), null, true);
            IEntityBehaviour opponent = AddTank(new float2(7, 2), null);

            _viewModel.Initialize(TEST_PULSE_DURATION, true);
            Fire(opponent);
            opponent.Transform.WorldPosition = new float2(4, 1);
            _viewModel.Tick(TEST_PULSE_DURATION / 2);

            Assert.AreEqual((new Vector2(0.875f, 0.5f), 0.5f), _viewModel.Pulses[0]);

            Fire(opponent);
            _viewModel.Tick(TEST_PULSE_DURATION / 2);

            Assert.AreEqual(1, _viewModel.Pulses.Count);
            Assert.AreEqual((new Vector2(0.5f, 0.75f), 0.5f), _viewModel.Pulses[0]);

            _viewModel.Tick(TEST_PULSE_DURATION / 2);

            Assert.IsEmpty(_viewModel.Pulses);
        }

        [Test]
        public void IgnoresOutOfFrameShotsAndClearsPreviousRoundPulses()
        {
            AddTank(new float2(1, 2), _firstTeam, true);
            IEntityBehaviour opponent = AddTank(new float2(9, 2), _secondTeam);

            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            Fire(opponent);
            opponent.Transform.WorldPosition = new float2(6, 3);
            _viewModel.Tick(0);

            Assert.IsEmpty(_viewModel.Pulses);

            Fire(opponent);
            _viewModel.Tick(0);

            Assert.AreEqual(1, _viewModel.Pulses.Count);

            _bus.Publish(_map, null);
            _viewModel.Tick(0);

            Assert.IsEmpty(_viewModel.Pulses);
        }

        private IEntityBehaviour AddTank(
            float2 position, TeamId? team, bool isLocal = false)
        {
            IEntityBehaviour tank = Substitute.For<IEntityBehaviour>();
            ITransform transform = Substitute.For<ITransform>();
            ITransform muzzle = Substitute.For<ITransform>();
            IWeaponHolderBehaviour weapon = Substitute.For<IWeaponHolderBehaviour>();
            IHealthBehaviour health = Substitute.For<IHealthBehaviour>();

            tank.IsValid.Returns(true);
            tank.IsLocalPlayer.Returns(isLocal);
            tank.Transform.Returns(transform);
            tank.GetBehaviour<IWeaponHolderBehaviour>().Returns(weapon);
            tank.GetBehaviour<IHealthBehaviour>().Returns(health);
            transform.IsValid.Returns(true);
            transform.WorldPosition = position;
            muzzle.IsValid.Returns(true);
            muzzle.Right.Returns(new float2(0, 1));
            weapon.Entity.Returns(tank);
            weapon.MuzzlePoint.Returns(muzzle);

            health.ServerState.Returns(
                new BindableProperty<HealthState> { Value = new HealthState(1, 1) });

            ITeamParticipantBehaviour participant =
                Substitute.For<ITeamParticipantBehaviour>();

            if (team.HasValue)
            {
                PlayerState state = isLocal
                    ? _localTeam.AddPlayer(0, "").SetLocalPlayer(true)
                    : new PlayerState(0, "", team.Value);

                participant.State.Returns(state);
            }

            tank.GetBehaviour<ITeamParticipantBehaviour>().Returns(participant);
            _roster.Add(tank);

            return tank;
        }

        private void Fire(IEntityBehaviour player)
        {
            _bus.Publish(new WeaponUsed
            {
                Owner = player.GetBehaviour<IWeaponHolderBehaviour>()
            }, null);
        }
    }
}
