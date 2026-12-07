using Tanks.Core.Players;

namespace Tanks.Server
{
    public sealed class ClientData
    {
        public ClientData(
            string displayName,
            EquippedCosmetics equipped = default,
            string playerId = "",
            int teamIndex = 0,
            bool isDirectSceneTest = false)
        {
            DisplayName = displayName;
            Equipped = equipped;
            PlayerId = playerId;
            TeamIndex = teamIndex;
            IsDirectSceneTest = isDirectSceneTest;
        }

        public string DisplayName { get; }
        public bool IsDirectSceneTest { get; }
        public string PlayerId { get; }
        public int TeamIndex { get; }
        public EquippedCosmetics Equipped { get; }
    }
}
