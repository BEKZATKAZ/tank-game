using Tanks.Audio;
using Tanks.Client.Input;
using Tanks.Core.Settings;
using Tanks.Shared.Input;

namespace Tanks.UI.Playground.ContextWindows
{
    public sealed class ContextWindowsViewModel : IViewModel
    {
        public ContextWindowsViewModel(
            IInputService<ManualDriveInput> driveInput,
            IInputService<TurretInput> turretInput,
            IInputService<ItemInput> itemInput,
            IAudioPlayer audioPlayer,
            ISettingsService settings)
        {
            _driveInput = driveInput;
            _turretInput = turretInput;
            _itemInput = itemInput;
            _audioPlayer = audioPlayer;
            _settings = settings;
        }

        private const ushort INPUT_HANDLE = 28903;

        private readonly IInputService<ManualDriveInput> _driveInput;
        private readonly IInputService<TurretInput> _turretInput;
        private readonly IInputService<ItemInput> _itemInput;
        private readonly IAudioPlayer _audioPlayer;
        private readonly ISettingsService _settings;

        public bool IsOpen { get; private set; }

        public void SaveControlsMode(ControlsMode mode)
        {
            _settings.Write(PlayerSetting.ControlsMode, (int)mode);
            _settings.ApplyChanges();
        }

        public void ShowWindow()
        {
            _audioPlayer.PlayOneShot("event:/UI/Tutorial/Context_Start");

            if (IsOpen) return;
            IsOpen = true;

            _driveInput.Disable(INPUT_HANDLE);
            _turretInput.Disable(INPUT_HANDLE);
            _itemInput.Disable(INPUT_HANDLE);
        }

        public void Close()
        {
            if (IsOpen == false) return;

            IsOpen = false;
            _driveInput.Enable(INPUT_HANDLE);
            _turretInput.Enable(INPUT_HANDLE);
            _itemInput.Enable(INPUT_HANDLE);
        }
    }
}
