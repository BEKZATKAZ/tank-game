using NaughtyAttributes;
using System.Collections.Generic;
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

        [SerializeField] private bool _filterSceneInjectionByRole;

        private List<GameObject> _roleFilteredRoots;

        protected List<GameObject> SceneInjectionRoots =>
            _roleFilteredRoots ?? autoInjectGameObjects;

        protected void RegisterRoleFilteredInjection(
            IContainerBuilder builder,
            string excludedAssembly)
        {
            if (_filterSceneInjectionByRole == false || SceneInjectionRoots == null)
                return;

            _roleFilteredRoots = SceneInjectionRoots;
            autoInjectGameObjects = null;

            builder.RegisterBuildCallback(resolver =>
            {
                foreach (GameObject root in _roleFilteredRoots)
                {
                    if (root) InjectRoleComponents(resolver, root, excludedAssembly);
                }
            });
        }

        private static void InjectRoleComponents(
            IObjectResolver resolver,
            GameObject root,
            string excludedAssembly)
        {
            MonoBehaviour[] components =
                root.GetComponentsInChildren<MonoBehaviour>(true);

            foreach (MonoBehaviour component in components)
            {
                if (component == false) continue;

                string assembly = component.GetType().Assembly.GetName().Name;

                if (assembly != excludedAssembly) resolver.Inject(component);
            }
        }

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
