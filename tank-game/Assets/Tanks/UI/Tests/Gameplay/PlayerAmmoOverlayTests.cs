using NSubstitute;
using NUnit.Framework;
using Tanks.Client.Entities;
using Tanks.Client.Rendering;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Tanks.UI.Gameplay.PlayerStats;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class PlayerAmmoOverlayTests : ViewModelTestBase<PlayerAmmoViewModel>
    {
        private IClientEntityService _possession;
        private IEntityBehaviour _local;
        private ICameraMainService _cameraService;
        private ICamera _camera;
        private SpriteRenderer _sprite;

        protected override PlayerAmmoViewModel CreateViewModel()
        {
            _possession = Substitute.For<IClientEntityService>();
            _cameraService = Substitute.For<ICameraMainService>();
            _camera = Substitute.For<ICamera>();

            _camera.ViewportRect.Returns(new Rect(0, 0, 1, 1));

            _camera.WorldToRenderedViewportPoint(Arg.Any<float2>())
                .Returns(call => call.Arg<float2>());

            _cameraService.Get().Returns(_camera);

            _sprite = new GameObject("Tank", typeof(SpriteRenderer))
                .GetComponent<SpriteRenderer>();

            _local = CreateTank(new float2(0.25f, 0.5f), "Local");
            _local.IsLocalPlayer.Returns(true);
            _possession.GetPossessedEntity().Returns(_local);

            return new PlayerAmmoViewModel(_possession, _cameraService);
        }

        [TearDown]
        public void DestroySprite()
        {
            Object.DestroyImmediate(_sprite.gameObject);
        }

        [Test]
        public void PossessionChanged_MovesOverlayAndShowsSpectatedPlayersName()
        {
            const string name = "Spectated player";
            float2 position = new float2(0.75f, 0.5f);
            IEntityBehaviour next = CreateTank(position, name);
            Vector2? localPosition = ViewModel.ScreenPosition;

            Assert.That(ViewModel.SpectatorName, Is.Empty);

            _possession.Changed += Raise.Event<PossessedEntityChanged>(_local, next);

            Assert.That(ViewModel.ScreenPosition,
                Is.EqualTo(new Vector2(position.x, 1 - position.y)));

            Assert.That(ViewModel.SpectatorName, Is.EqualTo(name));

            _possession.Changed += Raise.Event<PossessedEntityChanged>(next, _local);

            Assert.That(ViewModel.ScreenPosition, Is.EqualTo(localPosition));
            Assert.That(ViewModel.SpectatorName, Is.Empty);

            _possession.Changed += Raise.Event<PossessedEntityChanged>(_local, null);

            Assert.That(ViewModel.ScreenPosition, Is.Null);
        }

        [Test]
        public void Update_HidesOffscreenOrHiddenTankAndRecovers()
        {
            float2 original = _local.Transform.WorldPosition;

            _local.Transform.WorldPosition.Returns(new float2(-1, original.y));
            ViewModel.Update();

            Assert.That(ViewModel.ScreenPosition, Is.Null);

            _local.Transform.WorldPosition.Returns(original);
            _sprite.enabled = false;
            ViewModel.Update();

            Assert.That(ViewModel.ScreenPosition, Is.Null);

            _sprite.enabled = true;
            ViewModel.Update();

            Assert.That(ViewModel.ScreenPosition, Is.Not.Null);
        }

        [Test]
        public void Update_HidesWithoutCameraOrCapacityAndShowsEmptyMagazine()
        {
            IReadOnlyWeapon weapon =
                _local.GetBehaviour<IWeaponHolderBehaviour>().CurrentWeapon;

            _cameraService.Get().Returns((ICamera)null);
            ViewModel.Update();

            Assert.That(ViewModel.ScreenPosition, Is.Null);

            _cameraService.Get().Returns(_camera);
            weapon.Ammo.Returns(new FixedAmmo(0));
            ViewModel.Update();

            Assert.That(ViewModel.ScreenPosition, Is.Null);

            FixedAmmo empty = new FixedAmmo(1);

            empty.Consume(empty.Max);
            weapon.Ammo.Returns(empty);
            ViewModel.Update();

            Assert.That(ViewModel.ScreenPosition, Is.Not.Null);
        }

        private IEntityBehaviour CreateTank(float2 position, string name)
        {
            IEntityBehaviour entity = Substitute.For<IEntityBehaviour>();
            ITransform transform = Substitute.For<ITransform>();
            IEntityRenderer renderer = Substitute.For<IEntityRenderer>();
            IReadOnlyWeapon weapon = Substitute.For<IReadOnlyWeapon>();
            PlayerState state = new PlayerState(1, name, default);

            transform.WorldPosition.Returns(position);
            renderer.GetAllSpriteRenderers().Returns(new[] { _sprite });
            weapon.Ammo.Returns(new InfiniteAmmo());

            entity.IsValid.Returns(true);
            entity.Transform.Returns(transform);
            entity.Require<IEntityRenderer>().Returns(renderer);
            entity.GetBehaviour<ITeamParticipantBehaviour>().State.Returns(state);
            entity.GetBehaviour<IWeaponHolderBehaviour>().CurrentWeapon.Returns(weapon);

            return entity;
        }
    }
}
