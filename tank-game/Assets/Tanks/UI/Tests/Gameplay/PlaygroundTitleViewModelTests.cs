using System;
using NSubstitute;
using NUnit.Framework;
using Tanks.Audio;
using Tanks.Localization;
using Tanks.UI.Playground.Title;

namespace Tanks.UI.Tests.Gameplay
{
    public sealed class PlaygroundTitleViewModelTests
    {
        [Test]
        public void ResolvesTitleAndPublishesRepeatedRequests()
        {
            IPlaygroundTitleService service = Substitute.For<IPlaygroundTitleService>();
            ILocalizationDatabase localization = Substitute.For<ILocalizationDatabase>();
            ILocalizedString entry = Substitute.For<ILocalizedString>();

            const string key = "intro";
            const string localizedTitle = "Localized title";

            entry.Get().Returns(localizedTitle);
            localization.TryGet(
                "Playground", $"tutorial.title.{key}", out Arg.Any<ILocalizedString>())
                .Returns(call =>
                {
                    call[2] = entry;
                    return true;
                });

            using PlaygroundTitleViewModel viewModel = new PlaygroundTitleViewModel(
                service, Substitute.For<IAudioPlayer>(), localization);

            Action<string> binding = Substitute.For<Action<string>>();
            viewModel.Title.Bind(binding);

            service.TitleRequested += Raise.Event<Action<string>>(key);
            service.TitleRequested += Raise.Event<Action<string>>(key);
            service.TitleRequested += Raise.Event<Action<string>>("missing");

            Assert.That(viewModel.Title.Value, Is.EqualTo(localizedTitle));
            binding.Received(2).Invoke(localizedTitle);
        }
    }
}
