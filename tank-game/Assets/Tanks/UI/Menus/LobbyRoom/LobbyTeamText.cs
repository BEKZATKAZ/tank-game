using System.Collections.Generic;
using System.Globalization;
using Tanks.Core.Lobbies;
using Tanks.Localization;

namespace Tanks.UI.Menus.LobbyRoom
{
    internal sealed class LobbyTeamText
    {
        public LobbyTeamText(ILocalizationDatabase localization)
        {
            _localization = localization;
        }

        private readonly ILocalizationDatabase _localization;

        public string Label(int team)
        {
            return team == 0
                ? Get("no-team", "No team")
                : string.Format(CultureInfo.CurrentCulture, Get("team-number", "Team {0}"),
                    team);
        }

        public List<string> Choices()
        {
            List<string> choices = new List<string>(LobbyTeams.MAX_TEAM + 1) { Label(0) };

            for (int team = LobbyTeams.MIN_TEAM; team <= LobbyTeams.MAX_TEAM; team++)
            {
                choices.Add(Label(team));
            }

            return choices;
        }

        public string Get(string key, string fallback) =>
            _localization.TryGet("Menus", "menu.lobby.teams." + key, out ILocalizedString text)
                ? text.Get() : fallback;
    }
}
