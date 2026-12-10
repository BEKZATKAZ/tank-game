using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Items;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Tanks.UI.Gameplay.Minimap;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed partial class MinimapViewModelTests
    {
        [TestCase(MinimapEnemyVisibility.None, 2, 0)]
        [TestCase(MinimapEnemyVisibility.WhenMakingNoise, 2, 1)]
        [TestCase(MinimapEnemyVisibility.All, 3, 0)]
        public void EnemyVisibilityControlsLiveMarkersAndFiringPulses(
            MinimapEnemyVisibility visibility, int tankCount, int pulseCount)
        {
            AddTank(new float2(1, 1), _firstTeam, true);
            AddTank(new float2(2, 1), _firstTeam);
            IEntityBehaviour enemy = AddTank(new float2(6, 1), _secondTeam);

            SetSessionVisibility(new MinimapSettings { EnemyVisibility = visibility });
            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            Fire(enemy);
            _viewModel.Tick(0);

            Assert.AreEqual(tankCount, _viewModel.Tanks.Count);
            Assert.AreEqual(pulseCount, _viewModel.Pulses.Count);
            if (visibility == MinimapEnemyVisibility.All)
                Assert.AreEqual(MinimapAffiliation.Enemy, _viewModel.Tanks[1].Affiliation);
        }

        [TestCase(MinimapProjectileVisibility.None, 0)]
        [TestCase(MinimapProjectileVisibility.Allies, 2)]
        public void ProjectileVisibilityFiltersEnemiesAndUnknownOwners(
            MinimapProjectileVisibility visibility, int count)
        {
            IEntityBehaviour local = AddTank(new float2(1, 1), _firstTeam, true);
            IEntityBehaviour teammate = AddTank(new float2(2, 1), _firstTeam);
            IEntityBehaviour enemy = AddTank(new float2(6, 1), _secondTeam);

            AddProjectile(local, new float2(1, 1));
            AddProjectile(teammate, new float2(2, 1));
            AddProjectile(enemy, new float2(6, 1));
            AddProjectile(null, new float2(7, 1));
            SetSessionVisibility(new MinimapSettings { ProjectileVisibility = visibility });
            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            _viewModel.Tick(0);

            Assert.AreEqual(count, _viewModel.Projectiles.Count);
            if (visibility == MinimapProjectileVisibility.None) return;

            Assert.AreEqual(MinimapAffiliation.Local,
                _viewModel.Projectiles[0].Affiliation);
            Assert.AreEqual(MinimapAffiliation.Teammate,
                _viewModel.Projectiles[1].Affiliation);
        }

        [TestCase(MinimapItemVisibility.None, 0)]
        [TestCase(MinimapItemVisibility.All, 1)]
        public void ItemVisibilityControlsPickupMarkers(
            MinimapItemVisibility visibility, int count)
        {
            ItemIdentifier id = new ItemIdentifier("pickup");
            IPickupBehaviour pickup = Substitute.For<IPickupBehaviour>();
            ITransform transform = Substitute.For<ITransform>();
            IClientItemConfig item = Substitute.For<IClientItemConfig>();

            pickup.ItemId.Returns(id);
            pickup.Transform.Returns(transform);
            transform.IsValid.Returns(true);
            transform.WorldPosition.Returns(new float2(2, 1));
            item.AccentColor.Returns(Color.magenta);
            _itemDatabase.Get(id).Returns(item);
            _pickupSpawner.GetActivePickups().Returns(new[] { pickup });

            SetSessionVisibility(new MinimapSettings { ItemVisibility = visibility });
            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            _viewModel.Tick(0);

            Assert.AreEqual(count, _viewModel.Pickups.Count);
        }

        private void SetSessionVisibility(MinimapSettings minimap)
        {
            _settings.GetSettings().Returns(new SessionSettings
            {
                GameMode = GameModeType.Teams,
                Minimap = minimap
            });
        }
    }
}
