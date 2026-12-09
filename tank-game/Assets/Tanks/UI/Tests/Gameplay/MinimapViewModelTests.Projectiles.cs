using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles;
using Tanks.UI.Gameplay.Minimap;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed partial class MinimapViewModelTests
    {
        private readonly List<IProjectileBehaviour> _activeProjectiles =
            new List<IProjectileBehaviour>();

        [Test]
        public void ProjectileColorsUseLiveOwnershipAndSurviveLocalElimination()
        {
            IEntityBehaviour local = AddTank(new float2(1, 1), _firstTeam, true);
            IEntityBehaviour teammate = AddTank(new float2(2, 1), _firstTeam);
            IEntityBehaviour enemy = AddTank(new float2(6, 1), _secondTeam);

            AddProjectile(local, new float2(1, 1));
            AddProjectile(teammate, new float2(2, 1));
            AddProjectile(enemy, new float2(6, 1));
            AddProjectile(null, new float2(7, 1));
            _viewModel.Initialize(TEST_PULSE_DURATION, false);
            _viewModel.Tick(0);

            Assert.AreEqual(MinimapAffiliation.Local,
                _viewModel.Projectiles[0].Affiliation);
            Assert.AreEqual(MinimapAffiliation.Teammate,
                _viewModel.Projectiles[1].Affiliation);
            Assert.AreEqual(MinimapAffiliation.Enemy,
                _viewModel.Projectiles[2].Affiliation);
            Assert.AreEqual(MinimapAffiliation.Unknown,
                _viewModel.Projectiles[3].Affiliation);

            _roster.Remove(local);
            local.IsValid.Returns(false);
            _viewModel.Tick(0);

            Assert.AreEqual(MinimapAffiliation.Unknown,
                _viewModel.Projectiles[0].Affiliation);
            Assert.AreEqual(MinimapAffiliation.Teammate,
                _viewModel.Projectiles[1].Affiliation);
            Assert.AreEqual(MinimapAffiliation.Enemy,
                _viewModel.Projectiles[2].Affiliation);
        }

        [Test]
        public void TracksLivePositionAndOmitsOutOfFrameAndReturnedProjectiles()
        {
            IEntityBehaviour remote = AddTank(new float2(1, 1), null);
            IProjectileBehaviour shot = AddProjectile(remote, new float2(9, 2));

            _viewModel.Initialize(TEST_PULSE_DURATION, true);
            _viewModel.Tick(0);

            Assert.IsEmpty(_viewModel.Projectiles);

            shot.Transform.WorldPosition = new float2(6, 3);
            _viewModel.Tick(0);

            Assert.AreEqual((new Vector2(0.75f, 0.25f), MinimapAffiliation.Enemy),
                _viewModel.Projectiles[0]);

            _activeProjectiles.Remove(shot);
            _viewModel.Tick(0);

            Assert.IsEmpty(_viewModel.Projectiles);
        }

        private IProjectileBehaviour AddProjectile(
            IEntityBehaviour owner, float2 position)
        {
            IProjectileBehaviour projectile = Substitute.For<IProjectileBehaviour>();
            ITransform transform = Substitute.For<ITransform>();
            IWeaponHolderBehaviour weapon = owner?.GetBehaviour<IWeaponHolderBehaviour>();

            transform.IsValid.Returns(true);
            transform.WorldPosition = position;
            projectile.Transform.Returns(transform);
            projectile.Owner.Returns(weapon);
            _activeProjectiles.Add(projectile);

            return projectile;
        }
    }
}
