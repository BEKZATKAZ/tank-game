using NSubstitute;
using NUnit.Framework;
using System;
using System.Reflection;
using Tanks.Server.AI;
using Tanks.Server.AI.Actions;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Unity.Behavior;
using Unity.Mathematics;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tanks.Server.Tests.Weapons
{
    public sealed class UseWeaponActionTests
    {
        private const float DELAY = 1.25f;
        private const float START = 10;

        private GameObject _target;
        private GameObject _otherTarget;
        private Func<Transform, bool, float, bool> _update;

        [SetUp]
        public void SetUp()
        {
            _target = new GameObject("Target");
            _otherTarget = new GameObject("Other target");
            UseWeaponAction action = new UseWeaponAction
            {
                FireDelaySeconds = new BlackboardVariable<float> { Value = DELAY }
            };

            MethodInfo method = typeof(UseWeaponAction).GetMethod(
                "UpdateFireDelay", BindingFlags.Instance | BindingFlags.NonPublic);

            _update = (Func<Transform, bool, float, bool>)method.CreateDelegate(
                typeof(Func<Transform, bool, float, bool>), action);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_target);
            Object.DestroyImmediate(_otherTarget);
        }

        [Test]
        public void SpawnedTurretProtectsItsOwnerAndTheirTeam()
        {
            IEntityService entities = Substitute.For<IEntityService>();
            IEntityBehaviour turret = Substitute.For<IEntityBehaviour>();
            IEntityBehaviour owner = Substitute.For<IEntityBehaviour>();
            IEntityBehaviour teammate = Substitute.For<IEntityBehaviour>();
            ITeamParticipantBehaviour ownerTeam = Substitute.For<ITeamParticipantBehaviour>();
            ITeamParticipantBehaviour allyTeam = Substitute.For<ITeamParticipantBehaviour>();
            SpawnableEntity spawnable = _otherTarget.AddComponent<SpawnableEntity>();
            HealthBehaviour health = _target.AddComponent<HealthBehaviour>();

            typeof(HealthBehaviour)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(health, null);

            spawnable.Construct(entities, new MessageBus());
            turret.GetBehaviour<ITeamParticipantBehaviour>()
                .Returns((ITeamParticipantBehaviour)null);

            turret.GetBehaviour<SpawnableEntity>().Returns(spawnable);
            entities.GetById(default).Returns((IEntityBehaviour)null);

            Assert.That(BotCombat.CanAttack(turret, _target.transform), Is.False);

            entities.GetById(default).Returns(owner);
            owner.GetBehaviour<ITeamParticipantBehaviour>().Returns(ownerTeam);
            ownerTeam.BelongsTo.Returns((Team)null);

            Assert.That(BotCombat.IsTeammate(turret, owner), Is.True);
            Assert.That(BotCombat.CanAttack(turret, _target.transform), Is.True);

            Team team = new Team(default);

            ownerTeam.BelongsTo.Returns(team);
            allyTeam.BelongsTo.Returns(team);
            teammate.GetBehaviour<ITeamParticipantBehaviour>().Returns(allyTeam);

            Assert.That(BotCombat.IsTeammate(turret, teammate), Is.True);
        }

        [Test]
        public void CanFireWithoutNavigationAndRequiresMobileBotsToSettle()
        {
            IWeaponHolderBehaviour weapon = Substitute.For<IWeaponHolderBehaviour>();
            IEntityBehaviour owner = Substitute.For<IEntityBehaviour>();
            ITransform muzzle = Substitute.For<ITransform>();
            IVelocity velocity = Substitute.For<IVelocity>();

            weapon.Entity.Returns(owner);
            weapon.CurrentWeapon.Returns(Substitute.For<IReadOnlyWeapon>());
            weapon.MuzzlePoint.Returns(muzzle);
            weapon.Velocity.Returns(velocity);
            muzzle.WorldPosition.Returns(new float2(300, -300));
            muzzle.Right.Returns(new float2(1, 0));

            _target.layer = LayerMask.NameToLayer("Entity");
            _target.transform.position = new Vector3(304, -300);
            _target.AddComponent<BoxCollider2D>();
            HealthBehaviour health = _target.AddComponent<HealthBehaviour>();

            typeof(HealthBehaviour)
                .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(health, null);

            UseWeaponAction action = new UseWeaponAction
            {
                Target = new BlackboardVariable<Transform> { Value = _target.transform }
            };

            MethodInfo method = typeof(UseWeaponAction).GetMethod(
                "IsReadyToFire", BindingFlags.Instance | BindingFlags.NonPublic);

            Func<IWeaponHolderBehaviour, bool> isReady =
                (Func<IWeaponHolderBehaviour, bool>)method.CreateDelegate(
                    typeof(Func<IWeaponHolderBehaviour, bool>), action);

            Physics2D.SyncTransforms();

            Assert.That(isReady(weapon), Is.True);

            muzzle.Right.Returns(new float2(-1, 0));

            Assert.That(isReady(weapon), Is.False);

            action.RequireAim.Value = false;

            Assert.That(isReady(weapon), Is.True);

            action.RequireAim.Value = true;

            AgentNavigationComponent navigation =
                _otherTarget.AddComponent<AgentNavigationComponent>();
            action.Navigation = new BlackboardVariable<AgentNavigationComponent>
            {
                Value = navigation
            };
            muzzle.Right.Returns(new float2(1, 0));
            navigation.SetDestination(new float2(308, -300));

            Assert.That(isReady(weapon), Is.False);

            navigation.HoldPosition();

            Assert.That(isReady(weapon), Is.True);
        }

        [Test]
        public void StartsDelayWhenAimedAndKeepsFiringWhileTargetRemainsVisible()
        {
            Transform target = _target.transform;
            float aimedAt = START + DELAY * 2;
            float firstShot = aimedAt + DELAY;

            Assert.That(_update(target, false, START), Is.False);
            Assert.That(_update(target, true, aimedAt), Is.False);
            Assert.That(_update(target, true, aimedAt + DELAY / 2), Is.False);
            Assert.That(_update(target, true, firstShot), Is.True);
            Assert.That(_update(target, true, firstShot + 0.01f), Is.True);
            Assert.That(_update(target, false, firstShot + 0.02f), Is.False);
            Assert.That(_update(target, true, firstShot + 0.03f), Is.True);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WaitsAgainAfterLosingSightOrChangingTarget(bool switchTarget)
        {
            Transform target = _target.transform;
            float firstShot = START + DELAY;
            float reacquiredAt = firstShot + DELAY;

            Assert.That(_update(target, true, START), Is.False);
            Assert.That(_update(target, true, firstShot), Is.True);

            if (switchTarget)
            {
                target = _otherTarget.transform;
            }
            else
            {
                Assert.That(_update(null, false, firstShot + DELAY / 2), Is.False);
            }

            Assert.That(_update(target, true, reacquiredAt), Is.False);
            Assert.That(_update(target, true, reacquiredAt + DELAY), Is.True);
        }
    }
}
