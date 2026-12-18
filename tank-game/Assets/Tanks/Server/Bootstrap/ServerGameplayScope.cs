using NaughtyAttributes;
using Tanks.Server.AI;
using Tanks.Server.AI.Navigation;
using Tanks.Server.Debriefing;
using Tanks.Server.Entities;
using Tanks.Server.GameModes;
using Tanks.Server.Generation;
using Tanks.Server.Generation.Crates;
using Tanks.Server.Lag;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Pickups;
using Unity.Multiplayer;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.Server.Bootstrap
{
    public sealed class ServerGameplayScope : GameplayScope
    {
        [SerializeField, Required] private PickupSpawnBehaviour _pickupSpawner;
        [SerializeField, Required] private CrateSpawner _crateSpawner;
        [SerializeField] private MatchDebriefingSettings _debriefing = new();

        protected override void Awake()
        {
#if UNITY_EDITOR
            MultiplayerRoleFlags role = MultiplayerRolesManager.ActiveMultiplayerRoleMask;
            if (role is MultiplayerRoleFlags.Client) return;
#endif

            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            base.Configure(builder);
            RegisterRoleFilteredInjection(builder, "Tanks.Client");

            builder.RegisterInstance(_debriefing);
            builder.Register<IMatchDebriefingSubmissionService,
                MatchDebriefingSubmissionService>(Lifetime.Singleton);

            builder.RegisterComponent(_pickupSpawner).As<IPickupSpawnBehaviour>();
            builder.RegisterComponent(_crateSpawner).As<ICrateSpawner>();

            builder.Register<
                IClientConnectionValidator, 
                ClientConnectionValidator>(Lifetime.Singleton);

            builder.Register<
                IConnectedClientService,
                ConnectedClientService>(Lifetime.Singleton);

            builder.Register<IHitSimulator, HitSimulator>(Lifetime.Singleton);
            builder.Register<ServerLobbyTeams>(Lifetime.Singleton);
            builder.Register<ILagCompensationService, LagCompensationService>(Lifetime.Singleton);
            builder.Register<IDamageService, AuthoritativeDamageService>(Lifetime.Singleton);
            builder.Register<INavigationGridService, NavigationGridService>(Lifetime.Singleton);

            builder.Register<DangerZoneBounds>(Lifetime.Singleton);
            builder.Register<AgentRoutePlanner>(Lifetime.Singleton);

            builder.Register<IBotDangerZoneService, BotDangerZoneService>(Lifetime.Singleton);
            builder.Register<IPathfindingService, AStarPathfindingService>(Lifetime.Singleton);
            builder.RegisterBuildCallback(resolver => resolver.Resolve<INavigationGridService>());

            builder.Register<ICrateGenerator, CrateGenerator>(Lifetime.Singleton);
            builder.Register<IEntitySpawner, EntitySpawner>(Lifetime.Singleton);
            builder.Register<IServerGameModeService, ServerGameModeService>(Lifetime.Scoped);
        }
    }
}
