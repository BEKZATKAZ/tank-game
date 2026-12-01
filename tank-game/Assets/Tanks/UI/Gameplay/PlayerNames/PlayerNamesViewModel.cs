using System.Collections.Generic;
using Tanks.Client.Entities;
using Tanks.Client.Rendering;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Teams;
using UnityEngine;

namespace Tanks.UI.Gameplay.PlayerNames
{
    public sealed class PlayerNameEntry
    {
        public bool IsVisible { get; internal set; }
        public string DisplayName { get; internal set; }
        public Vector2 ScreenPosition { get; internal set; }
    }

    public sealed class PlayerNamesViewModel : IViewModel
    {
        public PlayerNamesViewModel(
            IEntityService entities,
            IClientEntityService clientEntity,
            ICameraMainService camera)
        {
            _entities = entities;
            _clientEntity = clientEntity;
            _camera = camera;
        }

        public IReadOnlyDictionary<IEntityBehaviour, PlayerNameEntry> Entries => _entries;
        public string SpectatorName { get; private set; } = "";

        private readonly IEntityService _entities;
        private readonly IClientEntityService _clientEntity;
        private readonly ICameraMainService _camera;
        private readonly Dictionary<IEntityBehaviour, PlayerNameEntry> _entries = new();
        private readonly HashSet<IEntityBehaviour> _seen = new();
        private readonly List<IEntityBehaviour> _removed = new();

        public void Tick()
        {
            _seen.Clear();

            ICamera camera = _camera.Get();
            IEntityBehaviour possessed = _clientEntity.GetPossessedEntity();

            SpectatorName = possessed is { IsValid: true, IsLocalPlayer: false }
                ? possessed.GetBehaviour<ITeamParticipantBehaviour>()?.State?.DisplayName ?? ""
                : "";

            foreach (IEntityBehaviour entity in _entities.GetAllEntities())
            {
                if (entity is not { IsValid: true } || entity == possessed) continue;

                if (entity.GetBehaviour<IHealthBehaviour>()?.ServerState.Value.Current is not > 0)
                {
                    continue;
                }

                PlayerState state = entity.GetBehaviour<ITeamParticipantBehaviour>()?.State;
                if (state == null || state.IsEliminated) continue;
                _seen.Add(entity);

                if (_entries.TryGetValue(entity, out PlayerNameEntry entry) == false)
                {
                    entry = new PlayerNameEntry();
                    _entries.Add(entity, entry);
                }

                entry.IsVisible = false;

                if (TankOverlayProjection.TryProject(
                    entity, camera, out Vector2 position) == false)
                {
                    continue;
                }

                entry.ScreenPosition = position;
                entry.DisplayName = state.DisplayName;
                entry.IsVisible = true;
            }

            _removed.Clear();
            foreach (IEntityBehaviour entity in _entries.Keys)
            {
                if (_seen.Contains(entity) == false) _removed.Add(entity);
            }

            foreach (IEntityBehaviour entity in _removed) _entries.Remove(entity);
        }
    }
}
