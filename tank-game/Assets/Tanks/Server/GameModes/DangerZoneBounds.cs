using UnityEngine;

namespace Tanks.Server.GameModes
{
    public sealed class DangerZoneBounds
    {
        public Rect? SafeArea { get; private set; }
        public bool IsActive => SafeArea.HasValue;

        public void Publish(Rect? area)
        {
            SafeArea = area;
        }
    }
}
