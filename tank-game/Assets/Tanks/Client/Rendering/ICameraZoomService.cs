using Tanks.Core.Lobbies.Sessions;

namespace Tanks.Client.Rendering
{
    public interface ICameraZoomService
    {
        void SetStartingMode(CameraMode mode);
        void ToggleZoom();
    }
}
