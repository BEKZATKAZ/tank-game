using NSubstitute;
using NUnit.Framework;
using Tanks.Audio;
using Tanks.Client.Input;
using Tanks.Client.Playground.Dialogs;
using Tanks.Client.Rendering;
using Tanks.Core.Settings;
using Tanks.Localization;
using Tanks.Shared.Input;
using Tanks.Shared.Messaging;
using Tanks.UI.Gameplay.Input;
using Tanks.UI.Playground.ContextWindows;
using Tanks.UI.Playground.Dialogs;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class PlaygroundDialogViewModelTests
    {
        [TestCase(',')]
        [TestCase('.')]
        [TestCase('?')]
        [TestCase('!')]
        public void GetPunctuationPause_RequiresAnImmediatelyFollowingSpace(char mark)
        {
            float withSpace = PlaygroundDialogViewModel.GetPunctuationPause($"a{mark} b", 1);
            float atEnd = PlaygroundDialogViewModel.GetPunctuationPause($"a{mark}", 1);
            float beforeTab = PlaygroundDialogViewModel.GetPunctuationPause($"a{mark}\tb", 1);
            float beforeText = PlaygroundDialogViewModel.GetPunctuationPause($"a{mark}b", 1);

            Assert.That(withSpace, Is.Positive);
            Assert.That(atEnd, Is.Zero);
            Assert.That(beforeTab, Is.Zero);
            Assert.That(beforeText, Is.Zero);
        }

        [Test]
        public void GetPunctuationPause_CommaIsShorterThanSentencePause()
        {
            const string text = "a, b. c";
            float comma = PlaygroundDialogViewModel.GetPunctuationPause(text, 1);
            float period = PlaygroundDialogViewModel.GetPunctuationPause(text, 4);
            float letter = PlaygroundDialogViewModel.GetPunctuationPause("a b", 0);

            Assert.That(comma, Is.LessThan(period));
            Assert.That(letter, Is.Zero);
        }

        [Test]
        public void DialogueSkipRequiresCompletedReveal()
        {
            ILocalizationDatabase localization = Substitute.For<ILocalizationDatabase>();
            ILocalizedString text = Substitute.For<ILocalizedString>();
            IInputService<UIGameplayInput> input =
                Substitute.For<IInputService<UIGameplayInput>>();
            const string dialogueText = "Hello, tank.";

            text.Get().Returns(dialogueText);
            localization.TryGet(
                "Playground", Arg.Any<string>(), out Arg.Any<ILocalizedString>())
                .Returns(call =>
                {
                    call[2] = text;
                    return true;
                });
            input.Read().Returns(new UIGameplayInput { DialogueSkip = true });

            ContextWindowsViewModel contextWindows = CreateContextWindows();
            using PlaygroundDialogViewModel viewModel = CreateViewModel(
                localization, input, contextWindows);

            viewModel.Handle(new DialogRequested { Key = "test" }, null);
            viewModel.Tick(0);

            Assert.That(viewModel.FullDialogueText.Value, Is.EqualTo(dialogueText));
            Assert.That(viewModel.Label.Value, Is.Empty);
            Assert.That(viewModel.CanSkip.Value, Is.False);

            viewModel.Tick(dialogueText.Length);

            Assert.That(viewModel.Label.Value, Is.EqualTo(dialogueText));
            Assert.That(viewModel.CanSkip.Value, Is.True);

            contextWindows.ShowWindow();
            viewModel.Tick(0);

            Assert.That(viewModel.FullDialogueText.Value, Is.EqualTo(dialogueText));

            contextWindows.Close();
            viewModel.Tick(0);

            Assert.That(viewModel.FullDialogueText.Value, Is.Empty);
            Assert.That(viewModel.CanSkip.Value, Is.False);
        }

        [Test]
        public void DialogPlacementKeepsBoxAndPointerInsidePanel()
        {
            using PlaygroundDialogViewModel viewModel = CreateViewModel(
                Substitute.For<ILocalizationDatabase>(),
                Substitute.For<IInputService<UIGameplayInput>>());

            ICamera camera = Substitute.For<ICamera>();
            Vector2 panel = new Vector2(800, 600);
            Vector2 box = new Vector2(250, 100);

            camera.ViewportRect.Returns(new Rect(0, 0, 1, 1));
            camera.WorldToRenderedViewportPoint(Arg.Any<float2>())
                .Returns(new float2(1, 1));

            bool visible = viewModel.TryGetDialogPlacement(
                camera, Vector2.zero, panel, box, out float2 position, out float pointerX);

            Assert.That(visible, Is.True);
            Assert.That(position.x, Is.InRange(0, panel.x - box.x));
            Assert.That(position.y, Is.InRange(0, panel.y - box.y));
            Assert.That(pointerX, Is.InRange(0, box.x));
        }

        [Test]
        public void DialogueLoopStopsAtPunctuationAndCompletion()
        {
            IAudioFactory factory = Substitute.For<IAudioFactory>();
            IAudioInstance first = Substitute.For<IAudioInstance>();
            IAudioInstance second = Substitute.For<IAudioInstance>();
            ILocalizationDatabase localization = Substitute.For<ILocalizationDatabase>();
            IInputService<UIGameplayInput> input =
                Substitute.For<IInputService<UIGameplayInput>>();

            factory.CreateInstance("event:/UI/Tutorial/Dialogue_Loop")
                .Returns(first, second);

            using PlaygroundDialogViewModel viewModel = CreateViewModel(
                localization, input, audioFactory: factory);

            viewModel.Handle(new DialogRequested { Key = "Hello, tank." }, null);

            AdvanceToText(viewModel, "Hello");

            first.Received(1).Play();
            first.DidNotReceive().Stop(Arg.Any<bool>());

            AdvanceToText(viewModel, "Hello,");

            first.Received(1).Stop(false);
            first.Received(1).Dispose();
            second.DidNotReceive().Play();

            AdvanceToText(viewModel, "Hello, t");

            second.Received(1).Play();
            second.DidNotReceive().Stop(Arg.Any<bool>());

            AdvanceToText(viewModel, "Hello, tank.");

            second.Received(1).Stop(false);
            second.Received(1).Dispose();
        }

        private static void AdvanceToText(PlaygroundDialogViewModel viewModel, string text)
        {
            for (int step = 0; step < 3000 && viewModel.Label.Value != text; step++)
            {
                viewModel.Tick(0.001f);
            }

            Assert.That(viewModel.Label.Value, Is.EqualTo(text));
        }

        private static PlaygroundDialogViewModel CreateViewModel(
            ILocalizationDatabase localization,
            IInputService<UIGameplayInput> input,
            ContextWindowsViewModel contextWindows = null,
            IAudioFactory audioFactory = null)
        {
            return new PlaygroundDialogViewModel(
                localization,
                audioFactory ?? Substitute.For<IAudioFactory>(),
                Substitute.For<IMessageBus>(),
                input,
                contextWindows ?? CreateContextWindows());
        }

        private static ContextWindowsViewModel CreateContextWindows()
        {
            return new ContextWindowsViewModel(
                Substitute.For<IInputService<ManualDriveInput>>(),
                Substitute.For<IInputService<TurretInput>>(),
                Substitute.For<IInputService<ItemInput>>(),
                Substitute.For<IAudioPlayer>(),
                Substitute.For<ISettingsService>());
        }
    }
}
