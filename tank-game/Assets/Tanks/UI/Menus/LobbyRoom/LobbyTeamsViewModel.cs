using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using Tanks.Core;
using Tanks.Core.Lobbies;
using Tanks.Localization;
using Tanks.UI.Menus.Dialogs;
using Tanks.Utils;

namespace Tanks.UI.Menus.LobbyRoom
{
    public sealed class LobbyTeamsViewModel : IViewModel, IDisposable
    {
        public LobbyTeamsViewModel(
            ILobbyService service,
            IDialogScreenService dialog,
            ILocalizationDatabase localization)
        {
            _service = service;
            _dialog = dialog;
            _text = new LobbyTeamText(localization);
        }

        public BindableProperty<bool> Visible { get; } = new BindableProperty<bool>();
        public BindableProperty<bool> CanEdit { get; } = new BindableProperty<bool>();
        public BindableProperty<bool> IsUpdating { get; } = new BindableProperty<bool>();
        public BindableProperty<LobbySettingOption> Choice { get; } =
            new BindableProperty<LobbySettingOption>();
        public BindableProperty<string> Hint { get; } = new BindableProperty<string>("");

        private readonly ILobbyService _service;
        private readonly IDialogScreenService _dialog;
        private readonly LobbyTeamText _text;
        private List<string> _choices;
        private string _label;
        private bool _disposed;

        internal void Refresh(bool visible, bool canEdit, int team)
        {
            Visible.Value = visible;
            CanEdit.Value = visible && canEdit && IsUpdating.Value == false;
            if (visible == false) return;

            if (_choices == null || Choice.Value.SelectedIndex != team)
            {
                _choices ??= _text.Choices();
                _label ??= _text.Get("choose", "Choose team");
                Choice.Value = new LobbySettingOption
                {
                    Label = _label,
                    Choices = _choices,
                    SelectedIndex = team
                };
            }

            ICollection<LobbyPlayerState> players = _service.CurrentLobbyState.Players.Value.Values;

            Hint.Value = players.Any(player => player.TeamNumber == 0)
                ? _text.Get("unassigned", "Everyone must choose a team.")
                : LobbyTeams.CanStart(players) ? "" :
                    _text.Get("two-teams", "At least two teams need players.");
        }

        internal void RefreshLocale()
        {
            _choices = null;
            _label = null;
        }

        public async UniTask SetTeamAsync(int team)
        {
            if (_disposed || CanEdit.Value == false || IsUpdating.Value ||
                Choice.Value.SelectedIndex == LobbyTeams.Normalize(team)) return;

            LobbyId id = _service.CurrentLobbyState.Id.Value;
            IsUpdating.Value = true;

            try
            {
                ResultType result = await _service.SetTeamAsync(team);

                if (result.IsSuccess == false && IsCurrent(id))
                {
                    _dialog.ShowErrorFromCode("error.lobby", result.ErrorCode);
                }
            }
            catch (Exception)
            {
                if (IsCurrent(id)) _dialog.ShowErrorFromCode("error.lobby", "failed-to-update");
            }
            finally
            {
                IsUpdating.Value = false;
            }
        }

        public void Dispose()
        {
            _disposed = true;
            CanEdit.Value = false;
        }

        private bool IsCurrent(LobbyId id) =>
            _disposed == false && _service.CurrentLobbyState.Id.Value.Value == id.Value;
    }
}
