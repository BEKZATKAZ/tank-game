using System;

namespace Tanks.UI.Playground.Title
{
    public interface IPlaygroundTitleService
    {
        event Action<string> TitleRequested;

        void ShowTitle(string key);
    }
}
