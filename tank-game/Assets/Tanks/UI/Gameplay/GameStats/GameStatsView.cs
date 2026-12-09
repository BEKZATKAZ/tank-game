using System.Collections.Generic;
using Tanks.Shared.Teams;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.GameStats
{
    public sealed class GameStatsView : ViewBase<GameStatsViewModel>
    {
        private readonly Dictionary<PlayerState, PlayerElement> _rows = new();
        private readonly Dictionary<TeamId, VisualElement> _sections = new();

        private VisualElement _root;
        private Label _header;
        private ScrollView _playerList;

        protected override VisualElement GetRootElement() => _root;

        protected override void Initialize(VisualElement root)
        {
            _root = root.Q("GameStats");
            _header = _root.Q<Label>("GameStatsHeader");
            _playerList = _root.Q<ScrollView>("PlayerList");
        }

        protected override void Bind(GameStatsViewModel viewModel)
        {
            _root.EnableInClassList("game-stats--teams", viewModel.IsTeamsMode);
            viewModel.Header.Bind(RefreshHeader);
            viewModel.PlayerChanged += RefreshPlayer;

            if (viewModel.IsTeamsMode)
            {
                viewModel.Sections.Bind(RefreshSections);
                return;
            }

            viewModel.Players.Bind(RefreshPlayers);
        }

        protected override void Unbind(GameStatsViewModel viewModel)
        {
            viewModel.Header.Unbind(RefreshHeader);
            viewModel.PlayerChanged -= RefreshPlayer;
            viewModel.Sections.Unbind(RefreshSections);
            viewModel.Players.Unbind(RefreshPlayers);

            _playerList.Clear();
            _playerList.scrollOffset = Vector2.zero;
            _rows.Clear();
            _sections.Clear();
        }

        private void RefreshHeader(string title) => _header.text = title;

        private void RefreshPlayers(List<PlayerState> players)
        {
            RefreshRows(_playerList.contentContainer, players);
        }

        private void RefreshSections(IReadOnlyList<TeamStatsSection> sections)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                TeamStatsSection section = sections[i];

                if (_sections.TryGetValue(section.Id, out VisualElement element) == false)
                {
                    element = CreateSection();
                    _sections.Add(section.Id, element);
                }

                PlaceAt(_playerList.contentContainer, element, i);
                element.Q<Label>("TeamName").text = section.Name;
                element.Q<Label>("TeamScoreCaption").text = ViewModel.ScoreCaption;
                element.Q<Label>("TeamScore").text = section.Score.ToString();

                element.EnableInClassList("game-stats__team--local", section.IsLocalTeam);
                element.EnableInClassList("game-stats__team--spaced", i > 0);

                RefreshRows(element.Q("TeamPlayers"), section.Players);
            }
        }

        private static VisualElement CreateSection()
        {
            VisualElement section = new VisualElement();
            VisualElement header = new VisualElement();
            VisualElement scoreGroup = new VisualElement();

            Label name = new Label { name = "TeamName" };
            Label scoreCaption = new Label { name = "TeamScoreCaption" };
            Label score = new Label { name = "TeamScore" };

            section.AddToClassList("game-stats__team");
            header.AddToClassList("game-stats__team-header");
            scoreGroup.AddToClassList("game-stats__team-score");
            scoreCaption.AddToClassList("game-stats__team-score-caption");

            scoreGroup.Add(scoreCaption);
            scoreGroup.Add(score);
            header.Add(name);
            header.Add(scoreGroup);
            section.Add(header);
            section.Add(new VisualElement { name = "TeamPlayers" });

            return section;
        }

        private void RefreshRows(VisualElement roster, IReadOnlyList<PlayerState> players)
        {
            for (int i = 0; i < players.Count; i++)
            {
                PlayerState player = players[i];

                bool isNew = _rows.TryGetValue(player, out PlayerElement row) == false;

                if (isNew)
                {
                    row = new PlayerElement();
                    _rows.Add(player, row);
                }

                if (isNew || ViewModel.IsTeamsMode == false) RefreshPlayer(player);

                PlaceAt(roster, row, i);
            }

            for (int i = roster.childCount - 1; i >= players.Count; i--)
            {
                PlayerElement row = (PlayerElement)roster[i];
                _rows.Remove(row.Player);
                roster.RemoveAt(i);
            }
        }

        private void RefreshPlayer(PlayerState player)
        {
            if (_rows.TryGetValue(player, out PlayerElement row) == false) return;

            int score = ViewModel.IsTeamsMode ? 0 : ViewModel.GetScore(player);

            row.Set(player, score, ViewModel.FormatDisplayName(player));
            row.SetPing(ViewModel.FormatPing(player.PingMilliseconds));
        }

        private static void PlaceAt(VisualElement parent, VisualElement child, int index)
        {
            if (index < parent.childCount && parent[index] == child) return;

            child.RemoveFromHierarchy();
            parent.Insert(index, child);
        }
    }
}
