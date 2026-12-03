using NUnit.Framework;
using System.Collections.Generic;
using Tanks.Shared.Effects;
using UnityEngine;

namespace Tanks.Shared.Tests.Effects
{
    public sealed class EffectImmunityTests
    {
        private GameObject _gameObject;
        private IEffectOwnerBehaviour _owner;

        [SetUp]
        public void SetUp()
        {
            _gameObject = new GameObject();
            _owner = _gameObject.AddComponent<EffectOwnerBehaviour>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_gameObject);
        }

        [Test]
        public void SetImmune_RemovesEveryMatchingEntryAndReportsRemoval()
        {
            const EffectType TYPE = EffectType.Burning;
            EffectId first = _owner.ApplyEffect(TYPE, 5, "weapon");
            EffectId second = _owner.AddEffect(TYPE, 8);
            EffectId healing = _owner.AddEffect(EffectType.Healing, 5);
            List<(EffectId, EffectType, EffectEndReason)> entries =
                new List<(EffectId, EffectType, EffectEndReason)>();
            List<(EffectType, EffectEndReason)> types =
                new List<(EffectType, EffectEndReason)>();

            _owner.EntryEnded += (id, type, reason) =>
            {
                entries.Add((id, type, reason));
            };
            _owner.Ended += (type, reason) => types.Add((type, reason));

            _owner.SetImmune(TYPE, true);
            _owner.SetImmune(TYPE, true);

            Assert.That(_owner.Entries.Keys, Is.EquivalentTo(new[] { healing }));

            Assert.That(_owner.Effects.Keys,
                Is.EquivalentTo(new[] { EffectType.Healing }));

            Assert.That(entries, Is.EquivalentTo(new[]
            {
                (first, TYPE, EffectEndReason.Removed),
                (second, TYPE, EffectEndReason.Removed)
            }));

            Assert.That(types,
                Is.EqualTo(new[] { (TYPE, EffectEndReason.Removed) }));
        }

        [Test]
        public void AddEffect_ImmuneType_DoesNotReplaceOppositeEffect()
        {
            EffectId frozen = _owner.AddEffect(EffectType.Frozen, 5);
            _owner.SetImmune(EffectType.Burning, true);

            EffectId blocked = _owner.AddEffect(EffectType.Burning, 5);
            _owner.ExtendEffect(blocked, 2);

            Assert.That(_owner.HasEffect(blocked), Is.False);
            Assert.That(_owner.Entries.Keys, Is.EquivalentTo(new[] { frozen }));

            Assert.That(_owner.Effects.Keys,
                Is.EquivalentTo(new[] { EffectType.Frozen }));
        }

        [Test]
        public void OverrideEffect_ImmuneType_PreservesExistingEntry()
        {
            EffectId id = _owner.AddEffect(EffectType.Healing, 5);
            EffectEntry original = _owner.Entries[id];
            _owner.SetImmune(EffectType.Burning, true);

            _owner.OverrideEffect(id, EffectType.Burning, 8);

            Assert.That(_owner.TryGetEffect(id, out EffectEntry current), Is.True);
            Assert.That(current, Is.EqualTo(original));

            Assert.That(_owner.Effects.Keys,
                Is.EquivalentTo(new[] { EffectType.Healing }));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ApplyEffect_AfterImmunityClears_CanApplyAgain(bool restart)
        {
            const EffectType TYPE = EffectType.Burning;
            const string PRODUCER = "weapon";
            const float DURATION = 5;

            EffectId original = _owner.ApplyEffect(TYPE, DURATION, PRODUCER);
            _owner.SetImmune(TYPE, true);

            EffectId blocked = _owner.ApplyEffect(TYPE, DURATION, PRODUCER);
            _owner.ApplyEffect(TYPE, DURATION, PRODUCER, restart: restart);

            Assert.That(_owner.HasEffect(blocked), Is.False);
            Assert.That(_owner.Entries, Is.Empty);
            Assert.That(_owner.Effects, Is.Empty);

            _owner.SetImmune(TYPE, false);

            Assert.That(_owner.Entries, Is.Empty);
            Assert.That(_owner.Effects, Is.Empty);

            EffectId reapplied = _owner.ApplyEffect(
                TYPE, DURATION, PRODUCER, restart: restart);

            bool found = _owner.TryGetEffect(reapplied, out EffectEntry entry);

            Assert.That(reapplied, Is.Not.EqualTo(original));
            Assert.That(found, Is.True);
            Assert.That(entry.Type, Is.EqualTo(TYPE));
            Assert.That(entry.Duration, Is.EqualTo(DURATION));
        }
    }
}
