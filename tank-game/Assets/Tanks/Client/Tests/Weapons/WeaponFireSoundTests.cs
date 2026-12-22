using NSubstitute;
using NUnit.Framework;
using Tanks.Audio;
using Tanks.Client.Rendering;
using Tanks.Client.Weapons;
using Tanks.Core.Helpers;
using Tanks.Shared.Adapters;
using Tanks.Shared.Weapons;

namespace Tanks.Client.Tests.Weapons
{
    public sealed class WeaponFireSoundTests
    {
        private const string LOW_AMMO_PATH = "event:/SFX/Weapons/LowAmmo";

        private IAudioFactory _audioFactory;
        private IAudioPool _lowAmmoPool;
        private IWeaponHolderBehaviour _holder;
        private ITransform _transform;
        private WeaponFireSound _component;

        [SetUp]
        public void Setup()
        {
            _audioFactory = Substitute.For<IAudioFactory>();
            _lowAmmoPool = Substitute.For<IAudioPool>();
            _holder = Substitute.For<IWeaponHolderBehaviour>();
            _transform = Substitute.For<ITransform>();
            ICameraShakeService cameraShake = Substitute.For<ICameraShakeService>();

            _audioFactory.CreatePool(LOW_AMMO_PATH, Arg.Any<float>())
                .Returns(_lowAmmoPool);

            _holder.Transform.Returns(_transform);

            _component = new WeaponFireSound(_audioFactory, cameraShake);
            _component.Initialize(_holder);
        }

        [TestCase(0)]
        [TestCase(0.5f)]
        public void FirstShot_CreatesFirePoolAtCooldownRate(float cooldown)
        {
            IReadOnlyWeapon weapon = CreateWeapon("Cannon", cooldown);

            string firePath = FirePath(weapon);
            float expectedRate = cooldown > 0 ? 1 / cooldown : 0;

            _audioFactory.DidNotReceive().CreatePool(firePath, Arg.Any<float>());
            Fire(weapon);

            _audioFactory.Received(1).CreatePool(firePath, expectedRate);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Shots_ReuseFireAndLowAmmoPools(bool isPossessed)
        {
            IReadOnlyWeapon cannon = CreateWeapon("Cannon");
            IReadOnlyWeapon anotherCannon = CreateWeapon(cannon.Name);
            IReadOnlyWeapon laser = CreateWeapon("Laser");
            IAudioPool cannonPool = ConfigureFirePool(cannon);
            IAudioPool laserPool = ConfigureFirePool(laser);

            _holder.Entity.IsPossessed.Returns(isPossessed);

            Fire(cannon);
            _lowAmmoPool.DidNotReceive().PlayInstance(
                Arg.Any<ITransform>(), Arg.Any<bool>());

            anotherCannon.Ammo.Current.Returns((ushort)0);
            laser.Ammo.Current.Returns((ushort)0);

            Fire(laser);
            Fire(anotherCannon);

            cannonPool.Received(2).PlayInstance(_transform, isPossessed);
            laserPool.Received(1).PlayInstance(_transform, isPossessed);
            _lowAmmoPool.Received(2).PlayInstance(_transform, isPossessed);

            _audioFactory.Received(3).CreatePool(
                Arg.Any<string>(), Arg.Any<float>());

            _audioFactory.Received(1).CreatePool(LOW_AMMO_PATH, Arg.Any<float>());
            _audioFactory.Received(1).CreatePool(FirePath(cannon), Arg.Any<float>());
            _audioFactory.Received(1).CreatePool(FirePath(laser), Arg.Any<float>());
            _audioFactory.DidNotReceive().CreateInstance(Arg.Any<string>());
        }

        [Test]
        public void UpdateAndDestroy_TickAndDisposeEveryPool()
        {
            IReadOnlyWeapon cannon = CreateWeapon("Cannon");
            IReadOnlyWeapon laser = CreateWeapon("Laser");
            IAudioPool cannonPool = ConfigureFirePool(cannon);
            IAudioPool laserPool = ConfigureFirePool(laser);
            const float deltaTime = 0.1f;

            Fire(cannon);
            Fire(laser);
            _component.Update(deltaTime);

            cannonPool.Received(1).Tick(deltaTime);
            laserPool.Received(1).Tick(deltaTime);
            _lowAmmoPool.Received(1).Tick(deltaTime);

            _component.Destroy();

            cannonPool.Received(1).Dispose();
            laserPool.Received(1).Dispose();
            _lowAmmoPool.Received(1).Dispose();
        }

        [Test]
        public void DestroyBeforeFiring_DisposesLowAmmoPool()
        {
            _component.Destroy();

            _audioFactory.Received(1).CreatePool(
                Arg.Any<string>(), Arg.Any<float>());

            _lowAmmoPool.Received(1).Dispose();
        }

        private static IReadOnlyWeapon CreateWeapon(string name, float cooldown = 1)
        {
            IReadOnlyWeapon weapon = Substitute.For<IReadOnlyWeapon>();

            weapon.Name.Returns(name);
            weapon.Cooldown.DurationSeconds.Returns(cooldown);
            weapon.Recoil.DurationSeconds.Returns(1);

            weapon.Ammo.Max.Returns((ushort)10);
            weapon.Ammo.Current.Returns((ushort)10);
            return weapon;
        }

        private IAudioPool ConfigureFirePool(IReadOnlyWeapon weapon)
        {
            IAudioPool pool = Substitute.For<IAudioPool>();
            _audioFactory.CreatePool(FirePath(weapon), Arg.Any<float>()).Returns(pool);
            return pool;
        }

        private void Fire(IReadOnlyWeapon weapon)
        {
            _component.Handle(new WeaponUsed { Weapon = weapon.AsRequired() });
        }

        private static string FirePath(IReadOnlyWeapon weapon)
        {
            return $"event:/SFX/Weapons/{weapon.Name}/Fire";
        }
    }
}
