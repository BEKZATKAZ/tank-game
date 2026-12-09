using System.Collections.Generic;

namespace Tanks.Core.Lobbies
{
    public static class LobbyTeams
    {
        public const int MIN_TEAM = 1;
        public const int MAX_TEAM = 4;

        public static int Normalize(int team) =>
            team >= MIN_TEAM && team <= MAX_TEAM ? team : 0;

        public static bool SameTeam(int first, int second) =>
            Normalize(first) != 0 && first == second;

        public static bool CanStart(IEnumerable<LobbyPlayerState> players)
        {
            int firstTeam = 0;
            bool hasOpponent = false;

            foreach (LobbyPlayerState player in players)
            {
                int team = player.TeamNumber;
                if (team == 0) return false;
                if (firstTeam == 0) firstTeam = team;
                hasOpponent |= team != firstTeam;
            }

            return hasOpponent;
        }
    }
}
