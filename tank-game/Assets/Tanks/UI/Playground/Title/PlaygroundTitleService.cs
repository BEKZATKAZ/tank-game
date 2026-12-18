using System;
using UnityEngine;

namespace Tanks.UI.Playground.Title
{
    public sealed class PlaygroundTitleService : MonoBehaviour, IPlaygroundTitleService
    {
        public event Action<string> TitleRequested;

        public void ShowTitle(string key)
        {
            TitleRequested?.Invoke(key);
        }
    }
}
