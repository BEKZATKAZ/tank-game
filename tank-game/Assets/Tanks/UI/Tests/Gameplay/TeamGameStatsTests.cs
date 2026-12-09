using NSubstitute;
using NUnit.Framework;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Localization;
using Tanks.Shared.Teams;
using Tanks.UI.Gameplay.GameStats;
using Tanks.Utils;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class TeamGameStatsTests : ViewModelTestBase<GameStatsViewModel>
    {
        private Team _firstTeam;
        private Team _secondTeam;
        private PlayerState _firstPlayer;
        private ILocalizationDatabase _localization;
        private ILocalizedString _teamName;
        private ILocalizedString _scoreCaption;

        protected override GameStatsViewModel CreateViewModel()
        {
            ITeamBehaviourService teams = Substitute.For<ITeamBehaviourService>();
            var settings = Substitute.For<ISessionSettingsService>();
            _localization = Substitute.For<ILocalizationDatabase>();
            _teamName = Substitute.For<ILocalizedString>();
            _scoreCaption = Substitute.For<ILocalizedString>();
            _firstTeam = new Team(new TeamId(2));
            _secondTeam = new Team(new TeamId(9));

            _firstPlayer = _firstTeam.AddPlayer(6, "First");
            teams.CurrentRound.Returns(new BindableProperty<int>(1));
            teams.GetAllTeams().Returns(new[] { _secondTeam, _firstTeam });

            settings.GetSettings().Returns(new SessionSettings
            {
                GameMode = GameModeType.Teams,
                MaxScore = 5
            });

            MockLocalization("gameplay.stat.team-name", _teamName);
            MockLocalization("gameplay.stat.score", _scoreCaption);

            return new GameStatsViewModel(settings, teams, _localization);
        }

        [Test]
        public void Sections_FollowTeamIdAndRosterOrderAsScoresChange()
        {
            int refreshes = 0;

            ViewModel.Sections.Bind(_ => refreshes++);

            PlayerState second = _firstTeam.AddPlayer(3, "Second");
            PlayerState opponent = _secondTeam.AddPlayer(1, "Opponent");
            int beforeScore = refreshes;

            _secondTeam.AddScore(1);

            Assert.That(refreshes, Is.EqualTo(beforeScore + 1));
            Assert.That(ViewModel.IsTeamsMode, Is.True);
            Assert.That(ViewModel.Sections.Value[0].Id, Is.EqualTo(_firstTeam.Id));
            Assert.That(ViewModel.Sections.Value[1].Id, Is.EqualTo(_secondTeam.Id));
            Assert.That(ViewModel.Sections.Value[0].Players,
                Is.EqualTo(new[] { _firstPlayer, second }));
            Assert.That(ViewModel.Sections.Value[1].Players,
                Is.EqualTo(new[] { opponent }));
            Assert.That(ViewModel.Sections.Value[1].Score,
                Is.EqualTo(_secondTeam.Score.Value));
        }

        [Test]
        public void Removal_LeavesEmptyTeamAndStopsObservingRemovedPlayer()
        {
            TeamStatsSection section = ViewModel.Sections.Value[0];
            int changedRows = 0;

            ViewModel.PlayerChanged += _ => changedRows++;
            _firstTeam.AddScore(1);
            _firstTeam.RemovePlayer(_firstPlayer.PlayerId);
            _firstPlayer.SetPing(10);

            Assert.That(ViewModel.Sections.Value[0], Is.SameAs(section));
            Assert.That(section.Score, Is.EqualTo(_firstTeam.Score.Value));
            Assert.That(section.Players, Is.Empty);
            Assert.That(changedRows, Is.Zero);
        }

        [Test]
        public void LocalPlayerChange_RefreshesAccentOnceAndRefreshesRow()
        {
            TeamStatsSection section = ViewModel.Sections.Value[0];
            int sectionRefreshes = 0;
            int changedRows = 0;

            ViewModel.Sections.Bind(_ => sectionRefreshes++);
            ViewModel.PlayerChanged += _ => changedRows++;

            int initialRefreshes = sectionRefreshes;

            _firstPlayer.SetLocalPlayer(true);
            _firstPlayer.SetLocalPlayer(true);

            Assert.That(section.IsLocalTeam, Is.True);
            Assert.That(sectionRefreshes, Is.EqualTo(initialRefreshes + 1));
            Assert.That(changedRows, Is.EqualTo(1));

            _firstPlayer.SetEliminated(true);

            Assert.That(sectionRefreshes, Is.EqualTo(initialRefreshes + 1));
            Assert.That(changedRows, Is.EqualTo(2));
        }

        [Test]
        public void LocaleChange_RefreshesTeamLabelsAndPlayerFormatting()
        {
            int changedRows = 0;
            ViewModel.PlayerChanged += _ => changedRows++;

            _teamName.Get().Returns("Localized team");
            _scoreCaption.Get().Returns("Localized score");
            _localization.LocaleChanged += Raise.Event<LocaleChangedEventHandler>("fr");

            Assert.That(ViewModel.Sections.Value[0].Name, Is.EqualTo(_teamName.Get()));
            Assert.That(ViewModel.ScoreCaption, Is.EqualTo(_scoreCaption.Get()));
            Assert.That(changedRows, Is.EqualTo(1));

            _teamName.Received().AddVariable("number", _firstTeam.Id.Value);
            _teamName.Received().AddVariable("number", _secondTeam.Id.Value);
        }

        [Test]
        public void Dispose_StopsRosterScoreLocaleAndPlayerRefreshes()
        {
            int refreshes = 0;

            ViewModel.Sections.Bind(_ => refreshes++);
            ViewModel.PlayerChanged += _ => refreshes++;
            ViewModel.Dispose();

            int initialRefreshes = refreshes;

            _firstTeam.AddScore(1);
            _firstTeam.AddPlayer(2, "Late");
            _firstPlayer.SetLocalPlayer(true);
            _firstTeam.RemovePlayer(_firstPlayer.PlayerId);
            _localization.LocaleChanged += Raise.Event<LocaleChangedEventHandler>("fr");

            Assert.That(ViewModel.Sections.Value[0].Players,
                Is.EqualTo(new[] { _firstPlayer }));
            Assert.That(refreshes, Is.EqualTo(initialRefreshes));
        }

        private void MockLocalization(string key, ILocalizedString entry)
        {
            _localization.TryGet("Gameplay", key, out Arg.Any<ILocalizedString>())
                .Returns(call =>
                {
                    call[2] = entry;
                    return true;
                });
        }
    }
}
