using System.Collections.Generic;
using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Entities;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;
using UnityEngine;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class LovelyPictureTests : ItemBehaviourTestBase<LovelyPictureBehaviour>
    {
        [TestCase(true)]
        [TestCase(false)]
        public void Use_RestoresTimersAndRespectsHealingPermission(bool canHeal)
        {
            GameObject tank = new GameObject("Snapshot owner");

            try
            {
                const int duration = 8;
                const int pickupTick = 3;
                StatOwnerBehaviour stats = tank.AddComponent<StatOwnerBehaviour>();
                EffectOwnerBehaviour effects = tank.AddComponent<EffectOwnerBehaviour>();
                IHealthBehaviour healthBehaviour = Substitute.For<IHealthBehaviour>();
                IAuthoritativeHealth health = Substitute.For<IAuthoritativeHealth>();
                HealthState pickedUp = new HealthState(60, 100);

                MockOwner.GetBehaviour<StatOwnerBehaviour>().Returns(stats);
                MockOwner.GetBehaviour<EffectOwnerBehaviour>().Returns(effects);
                MockOwner.GetBehaviour<IHealthBehaviour>().Returns(healthBehaviour);
                healthBehaviour.Require<IAuthoritativeHealth>().Returns(health);
                healthBehaviour.CanHeal.Returns(canHeal);
                health.GetState().Returns(pickedUp);

                StatId timed = stats.AddStat(StatType.Speed, StatValueType.Flat, 1,
                    duration);

                StatId permanent = stats.AddStat(StatType.Speed, StatValueType.Flat, 1);
                EffectId effect = effects.AddEffect(EffectType.Healing, duration);

                stats.OnTick(pickupTick, 1);
                effects.OnTick(pickupTick, 1);
                Behaviour.OnPickup();

                stats.RemoveStat(permanent);

                StatId later = stats.AddStat(StatType.Speed, StatValueType.Flat, 1);

                stats.OnTick(duration, 1);
                effects.OnTick(duration, 1);
                health.GetState().Returns(new HealthState(20, 100));
                Behaviour.OnActiveUse();

                List<StatTimer> timers = new List<StatTimer>();
                stats.GetStatTimers(StatType.Speed, timers);

                health.Received(canHeal ? 1 : 0).SetState(pickedUp);
                Assert.That(stats.HasStat(later), Is.False);
                Assert.That(stats.HasStat(permanent), Is.True);
                Assert.That(stats.HasStat(timed), Is.True);
                Assert.That(timers, Has.Count.EqualTo(1));
                Assert.That(timers[0].RemainingSeconds, Is.EqualTo(duration - pickupTick));
                Assert.That(effects.TryGetEffect(effect, out EffectEntry entry), Is.True);
                Assert.That(entry.Duration, Is.EqualTo(duration - pickupTick));
            }
            finally
            {
                Object.DestroyImmediate(tank);
            }
        }
    }
}
