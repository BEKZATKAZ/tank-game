using System;
using Tanks.Client.Input.Bindings;
using Tanks.Client.Input.Driving;
using Tanks.Client.Input.Glyphs;
using Tanks.Shared.Input;
using Unity.Collections;
using UnityEngine.InputSystem;

namespace Tanks.Client.Input
{
    public abstract class InputServiceBase<T> :
        IInputService<T>, IInputBindingDisplaySource, IDisposable
        where T : unmanaged
    {
        protected InputServiceBase(IControlBindingService bindings = null)
        {
            DirectionalButtonProcessor.Register();
            Controls = new Controls();

            _bindings = bindings;
            _bindings?.Register(Controls.asset);

            Enable();
        }

        public bool IsEnabled => _disabled.Count == 0;
        public InputScheme CurrentScheme { get; private set; }

        protected Controls Controls { get; }

        private readonly NativeHashSet<ushort> _disabled = new(4, Allocator.Persistent) { 0 };
        private readonly IControlBindingService _bindings;

        public abstract T Read();

        public string GetCurrentBindingPath(string actionPath)
        {
            int mapSeparator = actionPath.IndexOf('/');
            int partSeparator = actionPath.IndexOf('/', mapSeparator + 1);
            string part = partSeparator < 0 ? null : actionPath[(partSeparator + 1)..];

            if (part != null) actionPath = actionPath[..partSeparator];

            InputAction action = Controls.asset.FindAction(actionPath);

            if (action == null) return null;

            string group = CurrentScheme == InputScheme.Gamepad
                ? Controls.GamepadScheme.bindingGroup
                : Controls.KeyboardMouseScheme.bindingGroup;

            InputBinding mask = InputBinding.MaskByGroup(group);

            foreach (InputBinding binding in action.bindings)
            {
                string path = binding.effectivePath;

                if (binding.isComposite || string.IsNullOrEmpty(path)) continue;

                if (part != null && (binding.isPartOfComposite == false ||
                    string.Equals(
                        binding.name, part, StringComparison.OrdinalIgnoreCase) == false))
                {
                    continue;
                }

                if (mask.Matches(binding)) return path;
                if (string.IsNullOrEmpty(binding.groups) == false) continue;

                string layout = InputControlPath.TryGetDeviceLayout(path);

                if (CurrentScheme == InputScheme.Gamepad && layout == "Gamepad")
                    return path;

                if (CurrentScheme == InputScheme.KeyboardAndMouse &&
                    layout is "Keyboard" or "Mouse")
                {
                    return path;
                }
            }

            return null;
        }

        public virtual void Dispose()
        {
            _bindings?.Unregister(Controls.asset);
            _disabled.Dispose();

            Controls.Disable();
            InputAssetLifetime.Destroy(Controls.asset);
        }

        public void Enable(ushort handle = 0)
        {
            if (_disabled.Remove(handle) == false) return;
            if (_disabled.Count > 0) return;

            Controls.Enable();
            InputSystem.onActionChange += OnActionChanged;
        }

        public void Disable(ushort handle = 0)
        {
            if (_disabled.Add(handle) == false) return;
            if (_disabled.Count >= 2) return;

            Controls.Disable();
            InputSystem.onActionChange -= OnActionChanged;
        }

        private void OnActionChanged(object obj, InputActionChange change)
        {
            if (change is not InputActionChange.ActionPerformed) return;

            InputAction action = (InputAction)obj;

            if (action.actionMap?.asset != Controls.asset) return;
            if (action.activeControl is null) return;

            CurrentScheme = action.activeControl.device switch
            {
                Keyboard or Mouse => InputScheme.KeyboardAndMouse,
                Gamepad => InputScheme.Gamepad,
                _ => InputScheme.KeyboardAndMouse
            };
        }
    }
}
