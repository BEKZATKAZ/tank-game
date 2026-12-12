using NSubstitute;
using NUnit.Framework;
using System.Reflection;
using Tanks.Core.Helpers;
using Tanks.Server.AI;
using Tanks.Server.Weapons.Projectiles;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Data.Actions;
using Tanks.Shared.Weapons.Projectiles;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;

namespace Tanks.Server.Tests.Weapons
{
    public sealed class BotCrateFiringTests
    {
        [TestCase("Default/Default_Action.asset", false)]
        [TestCase("BombLauncher/BL_Action.asset", true)]
        public void BotClosesInOnCratesWithDirectFire(string actionAsset, bool splash)
        {
            IWeaponHolderBehaviour holder = Substitute.For<IWeaponHolderBehaviour>();
            IReadOnlyWeapon weapon = Substitute.For<IReadOnlyWeapon>();
            IProjectilePoolService pool = Substitute.For<IProjectilePoolService>();
            ITransform muzzle = Substitute.For<ITransform>();
            IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
            float2 origin = new float2(300, -300);

            ProjectileLaunchActionConfig config = AssetDatabase
                .LoadAssetAtPath<ProjectileLaunchActionConfig>(
                    "Assets/Tanks/ScriptableObjects/Weapons/" + actionAsset);

            ProjectileLaunchAction action = new ProjectileLaunchAction(
                pool.AsRequired(), config.AsRequired(), muzzle);

            holder.Entity.Returns(entity);
            holder.MuzzlePoint.Returns(muzzle);
            holder.CurrentWeapon.Returns(weapon);
            weapon.UseAction.Returns(action);
            muzzle.WorldPosition.Returns(origin);

            BotCombat combat = new BotCombat();
            GameObject crate = new GameObject("Crate");

            try
            {
                crate.layer = LayerMask.NameToLayer("Entity");
                crate.AddComponent<BoxCollider2D>();
                HealthBehaviour health = crate.AddComponent<HealthBehaviour>();

                typeof(HealthBehaviour)
                    .GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(health, null);

                crate.AddComponent<CrateBehaviour>();
                crate.transform.position = (Vector2)(origin + new float2(10, 0));
                Physics2D.SyncTransforms();

                bool holdsAtRange = combat.TryGetFiringPosition(
                    holder, crate.transform, out bool retreat);

                Assert.That(holdsAtRange, Is.EqualTo(splash));
                Assert.That(retreat, Is.False);

                if (splash) return;

                crate.transform.position = (Vector2)(origin + new float2(2, 0));
                Physics2D.SyncTransforms();

                Assert.That(
                    combat.TryGetFiringPosition(holder, crate.transform, out _), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(crate);
            }
        }
    }
}
