using NUnit.Framework;
using System;
using System.Reflection;
using Tanks.Server.AI.Actions;
using Unity.Behavior;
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
