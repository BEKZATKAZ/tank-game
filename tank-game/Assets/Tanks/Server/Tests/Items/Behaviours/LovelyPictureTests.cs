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
        [TestCase(true, 20, true)]
        [TestCase(false, 20, false)]
        [TestCase(false, 80, true)]
        public void Use_RestoresSnapshot(bool canHeal, int currentHp, bool restoresHp)
        {
            GameObject tank = new GameObject("Snapshot owner");

            try
            {
                const int DURATION = 8;
                const int PICKUP_TICK = 3;
                StatOwnerBehaviour stats = tank.AddComponent<StatOwnerBehaviour>();
                EffectOwnerBehaviour effects = tank.AddComponent<EffectOwnerBehaviour>();
                IHealthBehaviour healthBehaviour = Substitute.For<IHealthBehaviour>();
                IAuthoritativeHealth health = Substitute.For<IAuthoritativeHealth>();
                HealthState pickedUp = new HealthState(60, 100);

                MockOwner.GetBehaviour<StatOwnerBehaviour>().Returns(stats);
                MockOwner.GetBehaviour<EffectOwnerBehaviour>().Returns(effects);
                MockOwner.GetBehaviour<IEffectOwnerBehaviour>().Returns(effects);
                MockOwner.GetBehaviour<IHealthBehaviour>().Returns(healthBehaviour);

                healthBehaviour.Require<IAuthoritativeHealth>().Returns(health);
                healthBehaviour.CanHeal.Returns(canHeal);
                health.GetState().Returns(pickedUp);

                StatId timed = stats.AddStat(
                    StatType.Speed, StatValueType.Flat, 1, DURATION);

                StatId permanent = stats.AddStat(StatType.Speed, StatValueType.Flat, 1);
                EffectId effect = effects.AddEffect(EffectType.Healing, DURATION);

                stats.OnTick(PICKUP_TICK, 1);
                effects.OnTick(PICKUP_TICK, 1);
                Behaviour.OnPickup();

                stats.RemoveStat(permanent);

                StatId later = stats.AddStat(StatType.Speed, StatValueType.Flat, 1);
                EffectId laterEffect = effects.AddEffect(EffectType.Frozen, DURATION);

                stats.OnTick(DURATION, 1);
                effects.OnTick(DURATION, 1);
                health.GetState().Returns(new HealthState(currentHp, pickedUp.Max));
                Behaviour.OnActiveUse();

                int remaining = DURATION - PICKUP_TICK;
                List<StatTimer> timers = new List<StatTimer>();
                stats.GetStatTimers(StatType.Speed, timers);

                if (restoresHp)
                {
                    health.Received(1).SetState(pickedUp);
                }
                else
                {
                    health.DidNotReceive().SetState(Arg.Any<HealthState>());
                }

                Assert.That(stats.HasStat(later), Is.False);
                Assert.That(stats.HasStat(permanent), Is.True);
                Assert.That(stats.HasStat(timed), Is.True);
                Assert.That(timers, Has.Count.EqualTo(1));
                Assert.That(timers[0].RemainingSeconds, Is.EqualTo(remaining));

                Assert.That(effects.HasEffect(laterEffect), Is.False);
                bool restoredEffect = effects.TryGetEffect(effect, out EffectEntry entry);

                Assert.That(restoredEffect, Is.True);
                Assert.That(entry.Type, Is.EqualTo(EffectType.Healing));
                Assert.That(entry.Duration, Is.EqualTo(remaining));
            }
            finally
            {
                Object.DestroyImmediate(tank);
            }
        }
    }
}
