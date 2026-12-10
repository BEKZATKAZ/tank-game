using System.Collections.Generic;

namespace Tanks.UI.Menus.LobbyRoom
{
    public sealed class LobbySettingOption
    {
        public LobbySetting Type;
        public string Label;
        public string SectionHeading;
        public List<string> Choices;
        public int SelectedIndex;
    }
}
