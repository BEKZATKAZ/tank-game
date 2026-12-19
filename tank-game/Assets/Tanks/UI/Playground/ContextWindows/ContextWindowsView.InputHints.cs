using LitMotion;
using System.Collections.Generic;
using Tanks.Client.Input.Glyphs;
using Tanks.Core.Settings;
using Tanks.UI.Elements;
using UnityEngine.UIElements;
using VContainer;

namespace Tanks.UI.Playground.ContextWindows
{
    public sealed partial class ContextWindowsView
    {
        private const float HINT_FADE_SECONDS = 0.25f;

        [Inject] private readonly IInputBindingDisplaySource _bindings;

        private VisualElement _driveHint;
        private VisualElement _simplifiedHint;
        private VisualElement _shootHint;
        private VisualElement _activeItemsHint;
        private VisualElement _activeHint;
        private List<InputGlyphLabel> _activeLabels;
        private MotionHandle _hintFade;

        public void ShowShootHint() => ShowInputHint(_shootHint);

        public void ShowActiveItemsHint() => ShowInputHint(_activeItemsHint);

        public void HideActiveItemsHint()
        {
            if (_activeHint == _activeItemsHint) HideInputHint();
        }

        public void HideInputHint()
        {
            if (_activeHint == null) return;

            VisualElement hint = _activeHint;

            _hintFade.TryCancel();

            _hintFade = LMotion.Create(hint.style.opacity.value, 0, HINT_FADE_SECONDS)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .WithOnComplete(ClearInputHint)
                .Bind(opacity => hint.style.opacity = opacity);
        }

        private void ResetInputHint()
        {
            _hintFade.TryCancel();
            ClearInputHint();
        }

        private void ClearInputHint()
        {
            if (_activeHint == null) return;

            _activeHint.style.display = DisplayStyle.None;
            _activeHint = null;
            _activeLabels = null;
        }

        private void InitializeInputHints(VisualElement root)
        {
            _driveHint = root.Q("DriveHint");
            _simplifiedHint = root.Q("SimplifiedHint");
            _shootHint = root.Q("ShootHint");
            _activeItemsHint = root.Q("ActiveItemsHint");
        }

        private void ShowDrivingHint(ControlsMode mode)
        {
            ShowInputHint(mode == ControlsMode.Classic ? _driveHint : _simplifiedHint);
        }

        private void ShowInputHint(VisualElement hint)
        {
            if (ViewModel == null) return;

            ResetInputHint();
            _activeHint = hint;
            _activeLabels = hint.Query<InputGlyphLabel>().ToList();

            foreach (InputGlyphLabel label in _activeLabels)
            {
                label.SetBindingDisplaySource(_bindings);
                label.Refresh();
            }

            hint.style.opacity = 0;
            hint.style.display = DisplayStyle.Flex;

            _hintFade = LMotion.Create(0f, 1, HINT_FADE_SECONDS)
                .WithScheduler(MotionScheduler.UpdateIgnoreTimeScale)
                .Bind(opacity => hint.style.opacity = opacity);
        }

        private void LateUpdate()
        {
            if (_activeLabels == null) return;

            foreach (InputGlyphLabel label in _activeLabels)
            {
                label.Refresh();
            }
        }
    }
}
