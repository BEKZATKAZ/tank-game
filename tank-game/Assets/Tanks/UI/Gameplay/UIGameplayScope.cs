using Tanks.Client.Bootstrap;
using Tanks.Client.Input;
using Tanks.Client.Input.Glyphs;
using Tanks.Core.Common.Scenes;
using Tanks.Shared.Items.Pickups;
using Tanks.UI.Gameplay.ActiveItems;
using Tanks.UI.Gameplay.Effects;
using Tanks.UI.Gameplay.Eliminated;
using Tanks.UI.Gameplay.GameStats;
using Tanks.UI.Gameplay.Input;
using Tanks.UI.Gameplay.ItemDescription;
using Tanks.UI.Gameplay.ItemList;
using Tanks.UI.Gameplay.ItemTagline;
using Tanks.UI.Gameplay.Killfeed;
using Tanks.UI.Gameplay.Minimap;
using Tanks.UI.Gameplay.Pause;
using Tanks.UI.Gameplay.PickupFeed;
using Tanks.UI.Gameplay.PlayerNames;
using Tanks.UI.Gameplay.PlayerStats;
using Tanks.UI.Gameplay.StartCountdown;
using Tanks.UI.Gameplay.Timer;
using Tanks.UI.Menus.Dialogs;
using Tanks.UI.Menus.Sections;
using Tanks.UI.Menus.Settings;
using Tanks.UI.Playground.ContextWindows;
using Tanks.UI.Playground.Dialogs;
using Tanks.UI.Playground.Fade;
using Tanks.UI.Playground.Title;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Tanks.UI.Gameplay
{
    public sealed class UIGameplayScope : LifetimeScope
    {
        [SerializeField] private DialogScreenService _pauseDialog;
        [SerializeField] private PlaygroundTitleService _playgroundTitleService;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.Register<PlaygroundDialogViewModel>(Lifetime.Transient);
            builder.Register<ContextWindowsViewModel>(Lifetime.Scoped);
            builder.Register<PlaygroundFadeViewModel>(Lifetime.Transient);

            if (_playgroundTitleService != null)
            {
                builder.RegisterComponent(_playgroundTitleService)
                    .As<IPlaygroundTitleService>();
                builder.Register<PlaygroundTitleViewModel>(Lifetime.Transient);
            }

            builder.Register<PauseMenuViewModel>(Lifetime.Singleton);
            builder.Register<IMenuSectionService, PauseMenuSectionService>(Lifetime.Singleton);
            builder.Register<IGameplayExitService, GameplayExitService>(Lifetime.Singleton);

            builder.Register<DialogScreenViewModel>(Lifetime.Transient);
            builder.RegisterComponent(_pauseDialog).As<IDialogScreenService>();
            builder.RegisterSettings();

            builder.Register<StartCountdownViewModel>(Lifetime.Transient);
            builder.Register<EliminatedViewModel>(Lifetime.Transient);

            builder.Register<ItemDescriptionViewModel>(Lifetime.Transient);
            builder.Register<ItemTaglineViewModel>(Lifetime.Transient);
            builder.Register<ItemListViewModel>(Lifetime.Transient);
            builder.Register<ActiveItemsViewModel>(Lifetime.Transient);

            builder.Register<PlayerHealthViewModel>(Lifetime.Transient);
            builder.Register<PlayerNamesViewModel>(Lifetime.Transient);
            builder.Register<PlayerAmmoViewModel>(Lifetime.Transient);
            builder.Register<PlayerStatsViewModel>(Lifetime.Transient);
            builder.Register<EffectsViewModel>(Lifetime.Transient);

            builder.Register<GameStatsViewModel>(Lifetime.Transient);
            builder.Register<TimerViewModel>(Lifetime.Transient);
            builder.Register<KillfeedViewModel>(Lifetime.Transient);
            builder.Register<PickupFeedViewModel>(Lifetime.Transient);
            builder.Register<MinimapViewModel>(Lifetime.Transient)
                .WithParameter(resolver =>
                {
                    resolver.TryResolve(out IPickupSpawnBehaviour spawner);
                    return spawner;
                });

            builder.Register<UIGameplayInputService>(Lifetime.Singleton)
                .As<IInputService<UIGameplayInput>, IInputBindingDisplaySource>();
        }
    }
}
