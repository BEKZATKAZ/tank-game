using NaughtyAttributes;
using Tanks.Shared.Driving;
using Tanks.Shared.Entities;
using Tanks.Shared.GameModes;
using Tanks.Shared.Generation;
using Tanks.Shared.Generation.Mazes;
using Tanks.Shared.Items;
using Tanks.Shared.Lag;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.Shared.Bootstrap
{
    public abstract class GameplayScope : LifetimeScope
    {
        [SerializeField, Required]
        private SharedProjectilePoolService _projectilePool;

        [SerializeField, Required]
        private TeamBehaviourService _teamService;

        [SerializeField, Required]
        private LagCompensationGateway _lagCompensation;

        [SerializeField]
        private GameModeBehaviourService _gameModeService;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_projectilePool).As<IProjectilePoolService>();
            builder.RegisterComponent(_teamService).As<ITeamBehaviourService>();
            builder.RegisterComponent(_lagCompensation).As<ILagCompensationGateway>();

            if (_gameModeService)
            {
                builder.RegisterComponent(_gameModeService).As<IGameModeBehaviourService>();
            }

            builder.Register<IMazeGenerator, DFSGenerator>(Lifetime.Singleton);
            builder.Register<ITilemapGenerator, TilemapGenerator>(Lifetime.Singleton);
            builder.Register<ICurrentTilemapService, CurrentTilemapService>(Lifetime.Singleton);

            builder.Register<IItemDatabase, SharedItemDatabase>(Lifetime.Singleton);
            builder.Register<IMessageBus, MessageBus>(Lifetime.Singleton);
            builder.Register<IWeaponFactory, WeaponFactory>(Lifetime.Singleton);
            builder.Register<IEntityService, EntityService>(Lifetime.Singleton);
            builder.Register<DirectionalDriveResolverService>(Lifetime.Singleton);

            builder.RegisterBuildCallback(resolver =>
                resolver.Resolve<ICurrentTilemapService>());
        }
    }
}
