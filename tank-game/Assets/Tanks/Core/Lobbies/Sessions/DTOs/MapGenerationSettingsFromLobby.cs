using System;

namespace Tanks.Core.Lobbies.Sessions.DTOs
{
    public enum MapThickness
    {
        Thin,
        Medium,
        Thick,
        Enormous
    }

    public enum MapSize
    {
        Small,
        Medium,
        Large,
        Diabolical
    }

    [Serializable]
    public struct MapGenerationSettingsFromLobby
    {
        public MapThickness Thickness;
        public MapSize Size;
    }
}
