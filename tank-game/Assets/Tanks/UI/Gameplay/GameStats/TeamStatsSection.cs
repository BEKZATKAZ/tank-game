using System.Collections.Generic;
using System.Linq;
using Tanks.Shared.Teams;

namespace Tanks.UI.Gameplay.GameStats
{
    public sealed class TeamStatsSection
    {
        internal TeamStatsSection(Team team)
        {
            Team = team;
            _players = team.Players.ToList();
            RefreshLocalTeam();
        }

        public TeamId Id => Team.Id;
        public string Name { get; internal set; }
        public int Score => Team.Score.Value;
        public bool IsLocalTeam { get; private set; }
        public IReadOnlyList<PlayerState> Players => _players;

        internal Team Team { get; }

        private readonly List<PlayerState> _players;

        internal void Add(PlayerState player)
        {
            _players.Add(player);
            IsLocalTeam |= player.IsLocalPlayer;
        }

        internal void Remove(PlayerState player)
        {
            _players.Remove(player);

            if (player.IsLocalPlayer) RefreshLocalTeam();
        }

        internal bool RefreshLocalTeam()
        {
            bool isLocal = _players.Exists(player => player.IsLocalPlayer);
            if (IsLocalTeam == isLocal) return false;

            IsLocalTeam = isLocal;
            return true;
        }
    }
}
