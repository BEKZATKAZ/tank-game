using NUnit.Framework;
using System;
using System.Reflection;
using Tanks.Server.AI.Actions;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Teams;
using Unity.Behavior;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Tanks.Server.Tests.Navigation
{
    public sealed class LookForPlayerActionTests
    {
        [Test]
        public void FindsEnemiesAccordingToConfiguredRangeAndRayCount()
        {
            const BindingFlags PRIVATE = BindingFlags.Instance | BindingFlags.NonPublic;
            GameObject observer = new GameObject("Observer");
            GameObject enemy = new GameObject("Enemy");

            try
            {
                observer.transform.position = new Vector3(300, -300);
                enemy.transform.position = observer.transform.position + Vector3.right * 8;
                enemy.AddComponent<BoxCollider2D>();
                enemy.AddComponent<TeamParticipantBehaviour>().enabled = false;
                HealthBehaviour health = enemy.AddComponent<HealthBehaviour>();
                EntityBehaviour entity = observer.AddComponent<EntityBehaviour>();

                typeof(EntityBehaviour).GetMethod("Awake", PRIVATE).Invoke(entity, null);
                typeof(HealthBehaviour).GetMethod("Awake", PRIVATE).Invoke(health, null);

                LookForPlayerAction action = new LookForPlayerAction
                {
                    Agent = new BlackboardVariable<EntityBehaviour> { Value = entity },
                    Target = new BlackboardVariable<Transform>(),
                    OutsideAim = new BlackboardVariable<Transform>()
                };

                MethodInfo method = typeof(LookForPlayerAction)
                    .GetMethod("FindPlayer", PRIVATE);

                Func<GameObject, Node.Status> scan = (Func<GameObject, Node.Status>)
                    method.CreateDelegate(typeof(Func<GameObject, Node.Status>), action);

                Physics2D.SyncTransforms();
                action.RayCount.Value = 1;

                Assert.That(scan(observer), Is.EqualTo(Node.Status.Failure));

                action.RayCount.Value = 4;
                action.Range.Value = 4;

                Assert.That(scan(observer), Is.EqualTo(Node.Status.Failure));

                action.Range.Value = 12;

                Assert.That(scan(observer), Is.EqualTo(Node.Status.Success));
                Assert.That(action.Target.Value, Is.EqualTo(enemy.transform));
            }
            finally
            {
                Object.DestroyImmediate(enemy);
                Object.DestroyImmediate(observer);
            }
        }
    }
}
