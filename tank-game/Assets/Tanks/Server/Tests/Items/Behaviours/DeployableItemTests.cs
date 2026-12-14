using System;
using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Entities;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Data.ActiveDetails;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class DeployableItemTests
    {
        [TestCase(typeof(ForceShieldBehaviour), "ForceShieldDeployable", 0)]
        [TestCase(typeof(RegenerationFieldBehaviour),
            "RegenerationFieldDeployable", 0)]
        [TestCase(typeof(DummySpeakerBehaviour), "DummySpeakerDeployable", 1)]
        [TestCase(typeof(TurretBehaviour), "FaithfulTurretDeployable", 1)]
        [TestCase(typeof(MalfunctioningTurretBehaviour), "MalfunctioningTurret", 1)]
        [TestCase(typeof(DummySpeakerBehaviour), "DummySpeakerDeployable", -1)]
        [TestCase(typeof(TurretBehaviour), "FaithfulTurretDeployable", -1)]
        [TestCase(typeof(MalfunctioningTurretBehaviour), "MalfunctioningTurret", -1)]
        public void Use_SpawnsConfiguredPrefabOnExpectedSide(
            Type type, string assetName, int side)
        {
            IEntitySpawner spawner = Substitute.For<IEntitySpawner>();
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
            ITransform transform = Substitute.For<ITransform>();
            IItemConfig config = Substitute.For<IItemConfig>();

            DeployableItemDetails details = AssetDatabase
                .LoadAssetAtPath<DeployableItemDetails>(
                    "Assets/Tanks/ScriptableObjects/Items/ActiveDetails/" +
                    assetName + ".asset");

            Assert.That(details, Is.Not.Null);
            Assert.That(details.Prefab, Is.Not.Null);

            float2 position = new float2(1000, 1000);
            float2 right = new float2(1, 0);
            DeployableItemBehaviourBase behaviour =
                (DeployableItemBehaviourBase)Activator.CreateInstance(type, spawner);

            config.ActiveConfig.Returns(new ActiveItemConfig(1, details));
            owner.Entity.Returns(entity);
            owner.Transform.Returns(transform);
            transform.WorldPosition.Returns(position);
            transform.Right.Returns(right);
            behaviour.Initialize(owner, config);

            GameObject blocker = null;

            try
            {
                if (side < 0)
                {
                    blocker = new GameObject("Deployable blocker");
                    blocker.transform.position = (Vector2)(position + right * 0.5f);
                    blocker.AddComponent<BoxCollider2D>().size = Vector2.one * 0.25f;
                    Physics2D.SyncTransforms();
                }

                behaviour.OnActiveUse();

                spawner.Received(1).Spawn(details.Prefab, entity, Arg.Is<float2>(
                    point => math.sign(math.dot(point - position, right)) == side &&
                        point.y == position.y));
            }
            finally
            {
                if (blocker) Object.DestroyImmediate(blocker);
            }
        }
    }
}
