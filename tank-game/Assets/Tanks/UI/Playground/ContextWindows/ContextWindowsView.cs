using Cysharp.Threading.Tasks;
using LitMotion;
using System.Collections.Generic;
using System.Linq;
using Tanks.Core.Settings;
using Tanks.UI.Playground.ContextWindows.Elements;
using UnityEngine.UIElements;

namespace Tanks.UI.Playground.ContextWindows
{
    public sealed partial class ContextWindowsView : ViewBase<ContextWindowsViewModel>
    {
        private VisualElement _root;
        private Dictionary<ContextWindowType, ContextWindow> _windows;
        private ContextWindow _openWindow;
        private ControlsMode _selectedControls;

        private int _bindingVersion;
        private MotionHandle _fade;

        protected override VisualElement GetRootElement() => _root;

        protected override void Initialize(VisualElement root)
        {
            _root = root.Q("ContextWindows");
            _windows = _root.Query<ContextWindow>().Build().ToDictionary(x => x.Type);
            InitializeInputHints(root);
        }

        protected override void Unbind(ContextWindowsViewModel viewModel)
        {
            _windows[ContextWindowType.TankControls].ButtonSelected -= OnControlsSelected;
            _bindingVersion++;
            HideOpenWindow();
            ResetInputHint();
            viewModel.Close();
        }

        protected override void Bind(ContextWindowsViewModel viewModel)
        {
            _windows[ContextWindowType.TankControls].ButtonSelected += OnControlsSelected;
        }

        private void OnControlsSelected(string buttonKey)
        {
            switch (buttonKey)
            {
                case "controls.classic-button":
                    _selectedControls = ControlsMode.Classic;
                    break;
                case "controls.simplified-button":
                    _selectedControls = ControlsMode.Modern;
                    break;
                default:
                    return;
            }

            ViewModel.SaveControlsMode(_selectedControls);
        }

        public void ShowControlsContextWindow()
        {
            ShowContextWindow(ContextWindowType.TankControls).Forget();
        }

        public void ShowStatsContextWindow()
        {
            ShowContextWindow(ContextWindowType.PlayerStats).Forget();
        }

        public void ShowActiveItemsContextWindow()
        {
            ShowContextWindow(ContextWindowType.ActiveItems).Forget();
        }

        private async UniTask ShowContextWindow(ContextWindowType type)
        {
            ContextWindowsViewModel viewModel = ViewModel;
            int bindingVersion = _bindingVersion;

            await UniTask.Delay(250, cancellationToken: destroyCancellationToken);
            if (viewModel == null || bindingVersion != _bindingVersion) return;

            ContextWindow window = _windows[type];
            if (_openWindow == window) return;

            HideOpenWindow();

            viewModel.ShowWindow();
            _openWindow = window;

            window.Closed += OnWindowClosed;
            window.style.opacity = 0;
            window.Show();

            _fade = LMotion
                .Create(0f, 1f, duration: 0.4f)
                .Bind(opacity => window.style.opacity = opacity);
        }

        private void HideOpenWindow()
        {
            if (_openWindow == null) return;

            _fade.TryCancel();
            _openWindow.Closed -= OnWindowClosed;
            _openWindow.Hide();
            _openWindow = null;
        }

        private void OnWindowClosed()
        {
            bool closedControls = _openWindow.Type == ContextWindowType.TankControls;

            _fade.TryCancel();
            _openWindow.Closed -= OnWindowClosed;
            _openWindow = null;
            ViewModel.Close();

            if (closedControls) ShowDrivingHint(_selectedControls);
        }
    }
}
