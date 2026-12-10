using System;

namespace Tanks.Core.Lobbies.Sessions.DTOs
{
    [Serializable]
    public struct MinimapSettingsFromLobby
    {
        public MinimapProjectileVisibility ProjectileVisibility;
        public MinimapItemVisibility ItemVisibility;
        public MinimapEnemyVisibility EnemyVisibility;
    }
}
