using Cysharp.Threading.Tasks;
using UnityEngine.UIElements;

namespace Tanks.UI.Menus.LobbyRoom.Elements
{
    internal sealed class LobbyTeamPicker
    {
        public LobbyTeamPicker(VisualElement root)
        {
            _root = root;
            _hint = root.Q<Label>("TeamHint");
            _selector = new LobbySettingSelector("TeamChoice");
            _selector.SelectionChanged += Select;
            _root.Insert(0, _selector);
        }

        private readonly VisualElement _root;
        private readonly Label _hint;
        private readonly LobbySettingSelector _selector;
        private LobbyTeamsViewModel _viewModel;

        public void Bind(LobbyTeamsViewModel viewModel)
        {
            _viewModel = viewModel;
            viewModel.Visible.Bind(SetVisible);
            viewModel.CanEdit.Bind(_selector.SetEnabled);
            viewModel.Choice.Bind(SetOption);
            viewModel.Hint.Bind(SetHint);
        }

        public void Unbind(LobbyTeamsViewModel viewModel)
        {
            viewModel.Visible.Unbind(SetVisible);
            viewModel.CanEdit.Unbind(_selector.SetEnabled);
            viewModel.Choice.Unbind(SetOption);
            viewModel.Hint.Unbind(SetHint);
            _viewModel = null;
        }

        private void Select(int index) => _viewModel?.SetTeamAsync(index).Forget();

        private void SetVisible(bool visible) =>
            _root.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        private void SetOption(LobbySettingOption option)
        {
            if (option != null) _selector.SetOption(option);
        }

        private void SetHint(string hint)
        {
            _hint.text = hint;
            _hint.style.display = hint.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }
    }
}
