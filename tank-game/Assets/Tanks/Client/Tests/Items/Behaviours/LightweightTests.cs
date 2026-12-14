using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Items.OnPickup;
using Tanks.Shared.Driving;
using Tanks.Shared.Items;
using Tanks.Shared.Tests.Items;
using UnityEngine;

namespace Tanks.Client.Tests.Items.Behaviours
{
    public sealed class LightweightTests :
        ItemBehaviourTestBase<LightweightBehaviour>
    {
        [Test]
        public void TireTracks_ResumeWhenTheLastCopyIsDestroyed()
        {
            GameObject tank = new GameObject("Lightweight owner");

            try
            {
                TankDriveBehaviour drive = tank.AddComponent<TankDriveBehaviour>();
                ItemIdentifier id = Config.Identifier;

                MockOwner.GetBehaviour<TankDriveBehaviour>().Returns(drive);

                Behaviour.OnPickup();
                Assert.That(drive.SuppressTireTracks, Is.True);

                LightweightBehaviour copy = PickUpCopy();

                MockOwner.GetInstanceCountOf(id).Returns(1);
                Behaviour.OnDestroy();

                Assert.That(drive.SuppressTireTracks, Is.True);

                MockOwner.GetInstanceCountOf(id).Returns(0);
                copy.OnDestroy();

                Assert.That(drive.SuppressTireTracks, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(tank);
            }
        }
    }
}
