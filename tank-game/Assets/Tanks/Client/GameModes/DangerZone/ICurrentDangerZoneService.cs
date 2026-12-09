using UnityEngine;

namespace Tanks.Client.GameModes.DangerZone
{
    public interface ICurrentDangerZoneService
    {
        Rect? SafeArea { get; }
    }
}
