using System;
using System.Collections.Generic;
using System.Linq;
using Tanks.Core.Lobbies;

namespace Tanks.Server.Bootstrap
{
    public sealed class ServerLobbyTeams
    {
        private Dictionary<string, int> _teams;

        public void SetTeams(Dictionary<string, int> teams, int playerCount)
        {
            if (teams == null || teams.Count != playerCount ||
                teams.Any(team => string.IsNullOrWhiteSpace(team.Key) ||
                    LobbyTeams.Normalize(team.Value) == 0) ||
                teams.Values.Distinct().Count() < 2)
            {
                throw new ArgumentException("Invalid lobby team assignments.", nameof(teams));
            }

            _teams = new Dictionary<string, int>(teams, StringComparer.Ordinal);
        }

        public bool TryGetTeam(string playerId, out int team)
        {
            if (_teams == null)
            {
                team = UnityEngine.Random.Range(1, 3);
                return true;
            }

            team = 0;
            return playerId != null && _teams.TryGetValue(playerId, out team);
        }
    }
}
