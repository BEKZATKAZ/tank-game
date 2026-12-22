using System;
using System.Collections.Generic;
using Tanks.Audio;
using Tanks.Client.Rendering;
using Tanks.Shared;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Data;

namespace Tanks.Client.Weapons
{
    public sealed class WeaponFireSound :
        NetworkComponent<IWeaponHolderBehaviour>,
        INetworkMessageHandler<WeaponUsed>
    {
        public WeaponFireSound(IAudioFactory audioFactory, ICameraShakeService cameraShake)
        {
            _audioFactory = audioFactory;
            _cameraShake = cameraShake;
            _lowAmmoPool = audioFactory.CreatePool("event:/SFX/Weapons/LowAmmo", rate: 5);
        }

        private readonly Dictionary<string, IAudioPool> _pools = new();
        private readonly IAudioPool _lowAmmoPool;
        private readonly IAudioFactory _audioFactory;
        private readonly ICameraShakeService _cameraShake;

        public void Handle(WeaponUsed message)
        {
            bool isPossessed = Behaviour.Entity.IsPossessed;
            IReadOnlyAmmo ammo = message.Weapon.Value.Ammo;

            IAudioPool pool = GetPool(message.Weapon.Value);
            pool.PlayInstance(Transform, isPossessed);

            // 30% or lower
            if (ammo.Current <= ammo.Max * 0.3f)
            {
                _lowAmmoPool.PlayInstance(Transform, isPossessed);
            }

            IRecoilConfig recoil = message.Weapon.Value.Recoil;
            bool isLocalPlayer = Behaviour.Entity.IsPossessed;

            _cameraShake.AddShake(new CameraImpulse(
                position: Transform.WorldPosition,
                amplitude: recoil.Amount * 0.15f,
                frequency: 4,
                radius: isLocalPlayer ? 1000 : 10,
                duration: recoil.DurationSeconds * 0.75f));
        }

        protected override void OnInitialize()
        {
            Behaviour.RegisterMessageHandler(this);
        }

        protected override void OnDestroy()
        {
            foreach (IAudioPool pool in _pools.Values) pool.Dispose();
            _lowAmmoPool.Dispose();
            _pools.Clear();
        }

        protected override void OnUpdate(float deltaTime)
        {
            foreach (var pool in _pools) pool.Value.Tick(deltaTime);
            _lowAmmoPool.Tick(deltaTime);
        }

        private IAudioPool GetPool(IReadOnlyWeapon weapon)
        {
            if (_pools.TryGetValue(weapon.Name, out IAudioPool pool)) return pool;

            float cooldown = weapon.Cooldown.DurationSeconds;
            float rate = cooldown > 0 ? 1 / cooldown : 0;

            pool = _audioFactory.CreatePool($"event:/SFX/Weapons/{weapon.Name}/Fire", rate);
            _pools[weapon.Name] = pool;

            return pool;
        }
    }
}
