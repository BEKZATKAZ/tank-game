using System;
using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Effects;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class EffectImmunityItemTests
    {
        [TestCase(typeof(FireExtinguisherBehaviour), EffectType.Burning)]
        [TestCase(typeof(UshankaBehaviour), EffectType.Frozen)]
        public void Immunity_LastsUntilLastCopyIsDestroyed(
            Type type, EffectType effect)
        {
            IItemOwnerBehaviour owner = Substitute.For<IItemOwnerBehaviour>();
            IEffectOwnerBehaviour effects = Substitute.For<IEffectOwnerBehaviour>();
            IItemConfig config = Substitute.For<IItemConfig>();
            ItemIdentifier id = new ItemIdentifier("immunity-test");
            ItemBehaviourBase first =
                (ItemBehaviourBase)Activator.CreateInstance(type);
            ItemBehaviourBase second =
                (ItemBehaviourBase)Activator.CreateInstance(type);

            owner.GetBehaviour<IEffectOwnerBehaviour>().Returns(effects);
            config.Identifier.Returns(id);
            first.Initialize(owner, config);
            second.Initialize(owner, config);

            first.OnPickup();
            effects.Received(1).SetImmune(effect, true);

            second.OnPickup();
            owner.GetInstanceCountOf(id).Returns(1);
            first.OnDestroy();

            effects.DidNotReceive().SetImmune(Arg.Any<EffectType>(), false);

            owner.GetInstanceCountOf(id).Returns(0);
            second.OnDestroy();

            effects.Received(1).SetImmune(effect, false);
        }
    }
}
