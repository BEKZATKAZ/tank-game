using NSubstitute;
using NUnit.Framework;
using Tanks.Audio;
using Tanks.Client.Input;
using Tanks.Core.Settings;
using Tanks.Shared.Input;
using Tanks.UI.Playground.ContextWindows;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class ContextWindowsViewModelTests
    {
        [Test]
        public void ClosingContextWindowHandsControlBackToGameplay()
        {
            IInputService<ManualDriveInput> drive =
                Substitute.For<IInputService<ManualDriveInput>>();

            IInputService<TurretInput> turret = Substitute.For<IInputService<TurretInput>>();
            IInputService<ItemInput> item = Substitute.For<IInputService<ItemInput>>();

            IAudioPlayer audioPlayer = Substitute.For<IAudioPlayer>();

            ContextWindowsViewModel viewModel = new ContextWindowsViewModel(
                drive, turret, item, audioPlayer, Substitute.For<ISettingsService>());

            viewModel.ShowWindow();

            Assert.That(viewModel.IsOpen, Is.True);
            audioPlayer.Received(1).PlayOneShot("event:/UI/Tutorial/Context_Start");
            drive.Received(1).Disable(Arg.Any<ushort>());
            turret.Received(1).Disable(Arg.Any<ushort>());
            item.Received(1).Disable(Arg.Any<ushort>());

            viewModel.Close();

            Assert.That(viewModel.IsOpen, Is.False);
            drive.Received(1).Enable(Arg.Any<ushort>());
            turret.Received(1).Enable(Arg.Any<ushort>());
            item.Received(1).Enable(Arg.Any<ushort>());
        }

        [TestCase(ControlsMode.Classic)]
        [TestCase(ControlsMode.Modern)]
        public void SavesSelectedControlsMode(ControlsMode mode)
        {
            ISettingsService settings = Substitute.For<ISettingsService>();

            ContextWindowsViewModel viewModel = new ContextWindowsViewModel(
                Substitute.For<IInputService<ManualDriveInput>>(),
                Substitute.For<IInputService<TurretInput>>(),
                Substitute.For<IInputService<ItemInput>>(),
                Substitute.For<IAudioPlayer>(),
                settings);

            viewModel.SaveControlsMode(mode);

            Received.InOrder(() =>
            {
                settings.Write(PlayerSetting.ControlsMode, (int)mode);
                settings.ApplyChanges();
            });
        }
    }
}
