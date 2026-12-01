using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Items.Behaviours.OnPickup;
using Tanks.Shared.Tests.Items;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Tanks.Client.Tests.Items.Behaviours
{
    public sealed class LikeADiamondTests : ItemBehaviourTestBase<LikeADiamondBehaviour>
    {
        [Test]
        public void Copies_BoostIndependentlyAndUnwindInReverse()
        {
            Light2D light = new GameObject().AddComponent<Light2D>();
            IEntityRenderer renderer = MockOwner.Entity.Require<IEntityRenderer>();

            renderer.GetAllLights().Returns(new[] { light });

            try
            {
                float initial = light.intensity;
                Behaviour.OnPickup();
                float boosted = light.intensity;

                LikeADiamondBehaviour second = PickUpCopy();

                Assert.That(boosted, Is.GreaterThan(initial));
                Assert.That(light.intensity, Is.GreaterThan(boosted));

                second.OnDestroy();
                Assert.That(light.intensity, Is.EqualTo(boosted));

                Behaviour.OnDestroy();
                Assert.That(light.intensity, Is.EqualTo(initial));
            }
            finally
            {
                Object.DestroyImmediate(light.gameObject);
            }
        }
    }
}
