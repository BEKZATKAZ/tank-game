using System;
using System.Collections.Generic;
using Tanks.Client.GameModes.DangerZone;
using Tanks.Client.Items;
using Tanks.Client.Player;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Adapters;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Generation;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Tanks.Shared.Weapons.Projectiles;
using UnityEngine;

namespace Tanks.UI.Gameplay.Minimap
{
    public sealed partial class MinimapViewModel : IViewModel, IDisposable,
        IMessageHandler<TilemapGenerated>, IMessageHandler<WeaponUsed>
    {
        public MinimapViewModel(
            IMessageBus bus,
            ICurrentTilemapService tilemap,
            ISpectatorTargetProvider players,
            ITeamBehaviourService teams,
            ISessionSettingsService settings,
            IProjectilePoolService projectilePool,
            IPickupSpawnBehaviour pickupSpawner,
            IClientItemDatabase itemDatabase,
            ICurrentDangerZoneService dangerZone)
        {
            _bus = bus;
            _tilemap = tilemap;
            _players = players;
            _teams = teams;
            _settings = settings;
            _projectilePool = projectilePool;
            _pickupSpawner = pickupSpawner;
            _itemDatabase = itemDatabase;
            _dangerZone = dangerZone;
        }

        public MinimapMap Map { get; private set; }
        public IReadOnlyList<(
            Vector2 Position, Vector2 Aim, MinimapAffiliation Affiliation)> Tanks => _tanks;

        public IReadOnlyList<(Vector2 Position, float Progress)> Pulses => _pulses;

        public Rect? SafeArea => Map != null && _dangerZone.SafeArea is Rect safeArea
            ? Map.FitSafeArea(safeArea)
            : null;

        private readonly IMessageBus _bus;
        private readonly ICurrentTilemapService _tilemap;
        private readonly ISpectatorTargetProvider _players;
        private readonly ITeamBehaviourService _teams;
        private readonly ISessionSettingsService _settings;
        private readonly ICurrentDangerZoneService _dangerZone;
        private readonly Dictionary<
            IEntityBehaviour, (Vector2 Position, TeamId? Team, double Time)> _shots =
            new Dictionary<IEntityBehaviour, (Vector2, TeamId?, double)>();

        private readonly List<IEntityBehaviour> _expired =
            new List<IEntityBehaviour>();

        private readonly List<(Vector2, Vector2, MinimapAffiliation)> _tanks =
            new List<(Vector2, Vector2, MinimapAffiliation)>();

        private readonly List<(Vector2, float)> _pulses =
            new List<(Vector2, float)>();

        private float _pulseDuration;
        private bool _allowUnassignedOpponents;
        private bool _subscribed;
        private double _elapsed;
        private MinimapSettings _defaultMinimap;

        public void Initialize(float pulseDuration, bool allowUnassignedOpponents)
        {
            _pulseDuration = pulseDuration;
            _allowUnassignedOpponents = allowUnassignedOpponents;
            _defaultMinimap = SessionSettingsMapper.ResolveMinimap(null,
                _settings.DefaultSettings);
            _subscribed = true;
            _bus.RegisterHandler<TilemapGenerated>(this);
            _bus.RegisterHandler<WeaponUsed>(this);

            if (_tilemap.Current is TilemapGenerated message) Handle(message, null);
        }

        public void Dispose()
        {
            if (_subscribed == false) return;

            _subscribed = false;
            _bus.UnregisterHandler<WeaponUsed>(this);
            _bus.UnregisterHandler<TilemapGenerated>(this);
        }

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            Map = MinimapMap.FromTilemap(message);
            _projectiles.Clear();
            _pickups.Clear();
            _shots.Clear();
            _tanks.Clear();
            _pulses.Clear();
        }

        public void Handle(WeaponUsed message, IMessageSender sender)
        {
            IEntityBehaviour shooter = message.Owner?.Entity;
            ITransform transform = shooter?.Transform;

            if (Map == null ||
                shooter is not { IsValid: true, IsLocalPlayer: false } ||
                transform is not { IsValid: true }) return;

            foreach (IEntityBehaviour player in _players.GetTargets())
            {
                if (player != shooter) continue;

                Vector2 position = (Vector2)transform.WorldPosition;
                TeamId? team = GetTeam(shooter);

                _shots[shooter] = (position, team, _elapsed);
                break;
            }
        }

        public void Tick(float unscaledDeltaTime)
        {
            _elapsed += unscaledDeltaTime;
            _projectiles.Clear();
            _pickups.Clear();
            _tanks.Clear();
            _pulses.Clear();

            if (Map == null) return;

            ISessionSettings session = _settings.GetSettings();
            bool freeForAll = _allowUnassignedOpponents ||
                session?.GameMode == GameModeType.Deathmatch;
            MinimapSettings visibility = _allowUnassignedOpponents
                ? _defaultMinimap : session?.Minimap ?? _defaultMinimap;
            TeamId? localTeam = freeForAll ? null : GetLocalTeam();

            UpdateTanks(localTeam, freeForAll, visibility.EnemyVisibility);
            if (visibility.EnemyVisibility == MinimapEnemyVisibility.WhenMakingNoise)
                UpdatePulses(localTeam, freeForAll);
            else
                _shots.Clear();

            if (visibility.ProjectileVisibility != MinimapProjectileVisibility.None)
            {
                UpdateProjectiles(localTeam, freeForAll, visibility.ProjectileVisibility);
            }

            if (visibility.ItemVisibility == MinimapItemVisibility.All)
                UpdatePickups();
        }

        private void UpdateTanks(
            TeamId? localTeam, bool freeForAll, MinimapEnemyVisibility visibility)
        {
            IEntityBehaviour local = null;

            foreach (IEntityBehaviour player in _players.GetTargets())
            {
                if (IsAlive(player) == false) continue;

                if (player.IsLocalPlayer)
                {
                    local = player;
                    continue;
                }

                MinimapAffiliation affiliation =
                    GetAffiliation(localTeam, GetTeam(player), freeForAll);

                if (affiliation == MinimapAffiliation.Teammate ||
                    (visibility == MinimapEnemyVisibility.All &&
                        affiliation == MinimapAffiliation.Enemy))
                {
                    AddTank(player, affiliation);
                }
            }

            if (local != null) AddTank(local, MinimapAffiliation.Local);
        }

        private void AddTank(IEntityBehaviour player, MinimapAffiliation affiliation)
        {
            ITransform transform = player.Transform;

            if (transform is not { IsValid: true }) return;

            Vector2 worldPosition = (Vector2)transform.WorldPosition;

            if (Map.TryProject(worldPosition, out Vector2 position) == false) return;

            IWeaponHolderBehaviour weapon =
                player.GetBehaviour<IWeaponHolderBehaviour>();

            ITransform muzzle = weapon?.MuzzlePoint;
            Vector2 heading = muzzle is { IsValid: true }
                ? (Vector2)muzzle.Right : Vector2.zero;

            _tanks.Add((position, new Vector2(heading.x, -heading.y), affiliation));
        }

        private void UpdatePulses(TeamId? localTeam, bool freeForAll)
        {
            _expired.Clear();

            foreach (var (shooter, (position, shooterTeam, time)) in _shots)
            {
                float progress = (float)((_elapsed - time) / _pulseDuration);

                if (progress >= 1)
                {
                    _expired.Add(shooter);
                    continue;
                }

                if (GetAffiliation(localTeam, shooterTeam, freeForAll)
                    != MinimapAffiliation.Enemy ||
                    Map.TryProject(position, out Vector2 projected) == false)
                {
                    continue;
                }

                _pulses.Add((projected, progress));
            }

            foreach (IEntityBehaviour shooter in _expired) _shots.Remove(shooter);
        }

        private TeamId? GetLocalTeam()
        {
            foreach (Team team in _teams.GetAllTeams())
            {
                foreach (PlayerState player in team.Players)
                {
                    if (player.IsLocalPlayer) return team.Id;
                }
            }

            return null;
        }

        private static TeamId? GetTeam(IEntityBehaviour player)
        {
            ITeamParticipantBehaviour participant =
                player.GetBehaviour<ITeamParticipantBehaviour>();

            return participant?.State?.BelongsTo;
        }

        private static bool IsAlive(IEntityBehaviour player)
        {
            if (player is not { IsValid: true }) return false;

            IHealthBehaviour health = player.GetBehaviour<IHealthBehaviour>();
            ITeamParticipantBehaviour participant =
                player.GetBehaviour<ITeamParticipantBehaviour>();

            return health?.ServerState.Value.Current > 0 &&
                participant?.State?.IsEliminated != true;
        }
    }
}
