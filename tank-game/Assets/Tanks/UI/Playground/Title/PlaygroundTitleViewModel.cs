using System;
using Tanks.Audio;
using Tanks.Localization;
using Tanks.Utils;

namespace Tanks.UI.Playground.Title
{
    public sealed class PlaygroundTitleViewModel : IViewModel, IDisposable
    {
        public PlaygroundTitleViewModel(
            IPlaygroundTitleService titleService,
            IAudioPlayer audioPlayer,
            ILocalizationDatabase localization)
        {
            _titleService = titleService;
            _audioPlayer = audioPlayer;
            _localization = localization;

            _titleService.TitleRequested += OnTitleRequested;
        }

        public BindableProperty<string> Title { get; } = new();

        private readonly IPlaygroundTitleService _titleService;
        private readonly IAudioPlayer _audioPlayer;
        private readonly ILocalizationDatabase _localization;

        public void Dispose()
        {
            _titleService.TitleRequested -= OnTitleRequested;
        }

        private void OnTitleRequested(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return;

            bool found = _localization.TryGet("Playground", $"tutorial.title.{key}", out var entry);
            if (found == false) return;

            string title = entry.Get();
            if (string.IsNullOrWhiteSpace(title)) return;

            _audioPlayer.PlayOneShot("event:/UI/Tutorial/Title");

            if (Title.Value == title)
            {
                Title.ForceRefresh();
                return;
            }

            Title.Value = title;
        }
    }
}
