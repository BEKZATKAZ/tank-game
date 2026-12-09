using NaughtyAttributes;
using Tanks.Audio;
using Tanks.Client.Connection;
using Tanks.Client.Entities;
using Tanks.Client.Entities.Health;
using Tanks.Client.GameModes;
using Tanks.Client.GameModes.DangerZone;
using Tanks.Client.Input;
using Tanks.Client.Input.Bindings;
using Tanks.Client.Input.Driving;
using Tanks.Client.Items;
using Tanks.Client.Player;
using Tanks.Client.Rendering;
using Tanks.Client.Visuals;
using Tanks.Client.Visuals.Hitstop;
using Tanks.Client.Weapons;
using Tanks.Localization;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Generation;
using Tanks.Shared.Items.Pickups;
using Unity.Multiplayer;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.Client.Bootstrap
{
    public sealed class ClientGameplayScope : GameplayScope
    {
        [SerializeField, Required] private CameraFollowService _cameraFollowService;
        [SerializeField, Required] private UnityCameraShakeService _shakeService;
        [SerializeField, Required] private UnityCameraZoomService _zoomService;
        [SerializeField, Required] private UnityVisualService _visualService;

        protected override void Configure(IContainerBuilder builder)
        {
#if UNITY_EDITOR
            MultiplayerRoleFlags role = MultiplayerRolesManager.ActiveMultiplayerRoleMask;
            if (role is not MultiplayerRoleFlags.Client) return;
#endif

            base.Configure(builder);
            RegisterPickupSpawner(builder);

            builder.Register<IControlBindingService, ControlBindingService>(Lifetime.Singleton);
            builder.Register<DirectionalDriveResolverService>(Lifetime.Singleton);
            builder.Register<DriveCommandService>(Lifetime.Singleton);

            builder.RegisterAudio(Lifetime.Singleton);
            builder.Register<ClientConnectionRecoveryService>(Lifetime.Singleton);
            builder.Register<ClientLocalhostService>(Lifetime.Singleton);
            builder.RegisterLocalization(Lifetime.Singleton);

            builder.Register<
                IInputService<ManualDriveInput>, 
                ManualMovementInputService>(Lifetime.Singleton);

            builder.Register<
                IInputService<TurretInput>, 
                TurretInputService>(Lifetime.Singleton);

            builder.Register<
                IInputService<ItemInput>,
                ItemInputService>(Lifetime.Singleton);

            builder.Register<IClientEntityService, ClientEntityService>(Lifetime.Singleton);
            builder.Register<ICameraMainService, CameraMainService>(Lifetime.Singleton);
            builder.Register<ISpectatorService, SpectatorService>(Lifetime.Singleton);
            builder.Register<ISpectatorTargetProvider, SpectatorTargetProvider>(Lifetime.Singleton);

            builder.Register<IClientItemDatabase, ClientItemDatabase>(Lifetime.Singleton);
            builder.Register<CurrentTilemapService>(Lifetime.Singleton)
                .AsSelf()
                .As<ICurrentTilemapService>();
            builder.RegisterBuildCallback(resolver =>
                resolver.Resolve<CurrentTilemapService>().Subscribe());
            builder.Register<CurrentDangerZoneService>(Lifetime.Singleton)
                .AsSelf()
                .As<ICurrentDangerZoneService>();
            builder.RegisterBuildCallback(resolver =>
                resolver.Resolve<CurrentDangerZoneService>().Subscribe());

            builder.Register<IHitstopService, HitstopService>(Lifetime.Singleton);
            builder.Register<IStressService, StressService>(Lifetime.Singleton);
            builder.Register<IShotIdGenerator, ShotIdGenerator>(Lifetime.Singleton);
            builder.Register<IDamageService, DamagePredictionService>(Lifetime.Singleton);

            builder.RegisterComponent(_zoomService).As<ICameraZoomService>();
            builder.RegisterComponent(_shakeService).As<ICameraShakeService>();
            builder.RegisterComponent(_cameraFollowService).As<ICameraFollowService>();
            builder.RegisterComponent(_visualService).As<IVisualService>();
        }

        private void RegisterPickupSpawner(IContainerBuilder builder)
        {
            if (autoInjectGameObjects == null) return;

            foreach (GameObject target in autoInjectGameObjects)
            {
                if (target == false ||
                    target.TryGetComponent(out PickupSpawnBehaviour spawner) == false)
                {
                    continue;
                }

                builder.RegisterInstance<IPickupSpawnBehaviour>(spawner);
                return;
            }
        }
    }
}
