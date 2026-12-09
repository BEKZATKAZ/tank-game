using System;
using System.Collections.Generic;
using System.Linq;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Localization;
using Tanks.Shared.Teams;
using Tanks.Utils;

namespace Tanks.UI.Gameplay.GameStats
{
    public sealed class GameStatsViewModel : IViewModel, IDisposable
    {
        public GameStatsViewModel(
            ISessionSettingsService settings,
            ITeamBehaviourService teamService,
            ILocalizationDatabase localization)
        {
            _settings = settings;
            _teamService = teamService;
            _localization = localization;
            IsTeamsMode = settings.GetSettings()?.GameMode == GameModeType.Teams;

            _teamService.CurrentRound.Bind(OnRoundChanged);
            _localization.LocaleChanged += OnLocaleChanged;
        }

        public event Action<PlayerState> PlayerChanged;

        public bool IsTeamsMode { get; }
        public string ScoreCaption { get; private set; }
        public BindableProperty<string> Header { get; } = new();

        public IReadOnlyBindableProperty<List<PlayerState>> Players => _players;
        public IReadOnlyBindableProperty<IReadOnlyList<TeamStatsSection>> Sections => _sections;

        private readonly ISessionSettingsService _settings;
        private readonly ITeamBehaviourService _teamService;
        private readonly ILocalizationDatabase _localization;

        private readonly Dictionary<TeamId, TeamStatsSection> _teams = new();
        private readonly BindableProperty<List<PlayerState>> _players = new(new());
        private readonly BindableProperty<IReadOnlyList<TeamStatsSection>> _sections =
            new(Array.Empty<TeamStatsSection>());

        private string _resultKey;

        public int GetScore(PlayerState player) => _teams[player.BelongsTo].Score;

        public string FormatDisplayName(PlayerState player)
        {
            return player.IsEliminated
                ? $"<s>{player.DisplayName}</s>" : player.DisplayName;
        }

        public string FormatPing(ulong milliseconds)
        {
            if (_localization.TryGet(
                "Gameplay", "gameplay.stat.ping-value", out ILocalizedString ping) == false)
            {
                return string.Empty;
            }

            ping.AddVariable("value", milliseconds);
            return ping.Get();
        }

        public void Dispose()
        {
            foreach (TeamStatsSection section in _teams.Values)
            {
                section.Team.Score.Unbind(OnTeamScoreChanged);
                section.Team.PlayerJoined -= OnPlayerJoined;
                section.Team.PlayerLeft -= OnPlayerLeft;

                foreach (PlayerState player in section.Players)
                {
                    player.Updated -= OnPlayerChanged;
                }
            }

            _teamService.CurrentRound.Unbind(OnRoundChanged);
            _localization.LocaleChanged -= OnLocaleChanged;
        }

        private void OnRoundChanged(int round)
        {
            _resultKey = null;
            RefreshHeader(round);

            if (IsTeamsMode) RefreshTeamLabels();

            Team[] newTeams = _teamService.GetAllTeams()
                .Where(team => _teams.ContainsKey(team.Id) == false)
                .ToArray();

            foreach (Team team in newTeams)
            {
                TeamStatsSection section = new TeamStatsSection(team);
                _teams.Add(team.Id, section);

                if (IsTeamsMode) section.Name = FormatTeamName(team.Id);

                foreach (PlayerState player in section.Players)
                {
                    player.Updated += OnPlayerChanged;
                }

                team.PlayerJoined += OnPlayerJoined;
                team.PlayerLeft += OnPlayerLeft;
            }

            if (IsTeamsMode && newTeams.Length > 0)
            {
                _sections.Value = _teams.Values.OrderBy(x => x.Id.Value).ToArray();
            }

            foreach (Team team in newTeams)
            {
                team.Score.Bind(OnTeamScoreChanged);
            }
        }

        private void OnTeamScoreChanged(int score)
        {
            RefreshRoster();

            ISessionSettings settings = _settings.GetSettings();

            if (settings is null || score < settings.MaxScore) return;

            TeamStatsSection localTeam = _teams.Values.FirstOrDefault(
                x => x.IsLocalTeam);

            _resultKey = localTeam?.Score == score
                ? "gameplay.victory"
                : "gameplay.defeat";

            RefreshHeader(_teamService.CurrentRound.Value);
        }

        private void OnPlayerJoined(PlayerState player)
        {
            _teams[player.BelongsTo].Add(player);
            player.Updated += OnPlayerChanged;
            RefreshRoster();
        }

        private void OnPlayerLeft(PlayerState player)
        {
            _teams[player.BelongsTo].Remove(player);
            player.Updated -= OnPlayerChanged;
            RefreshRoster();
        }

        private void OnPlayerChanged(PlayerState player)
        {
            if (_teams[player.BelongsTo].RefreshLocalTeam() && IsTeamsMode)
            {
                _sections.ForceRefresh();
            }

            PlayerChanged?.Invoke(player);
        }

        private void RefreshRoster()
        {
            if (IsTeamsMode)
            {
                _sections.ForceRefresh();
                return;
            }

            _players.Value.Clear();
            _players.Value.AddRange(_teams.Values
                .OrderByDescending(x => x.Score)
                .SelectMany(x => x.Players));

            _players.ForceRefresh();
        }

        private void OnLocaleChanged(string _)
        {
            RefreshHeader(_teamService.CurrentRound.Value);

            if (IsTeamsMode) RefreshTeamLabels();

            RefreshRoster();

            if (IsTeamsMode == false) return;

            foreach (TeamStatsSection section in _sections.Value)
            {
                foreach (PlayerState player in section.Players)
                {
                    PlayerChanged?.Invoke(player);
                }
            }
        }

        private void RefreshHeader(int round)
        {
            string key = _resultKey ?? "gameplay.game-stats";

            if (_localization.TryGet("Gameplay", key, out ILocalizedString header)
                == false) return;

            if (_resultKey is null) header.AddVariable("round", round);

            Header.Value = header.Get();
        }

        private void RefreshTeamLabels()
        {
            ScoreCaption = _localization.TryGet(
                "Gameplay", "gameplay.stat.score", out ILocalizedString score)
                ? score.Get() : string.Empty;

            foreach (TeamStatsSection section in _sections.Value)
            {
                section.Name = FormatTeamName(section.Id);
            }
        }

        private string FormatTeamName(TeamId id)
        {
            if (_localization.TryGet(
                "Gameplay", "gameplay.stat.team-name", out ILocalizedString name)
                == false) return $"Team {id.Value}";

            name.AddVariable("number", id.Value);
            return name.Get();
        }
    }
}
