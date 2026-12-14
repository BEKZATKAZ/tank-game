using Tanks.Core.Lobbies.Sessions;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using VContainer;

namespace Tanks.Client.Rendering
{
    public sealed class UnityCameraZoomService : MonoBehaviour, ICameraZoomService
    {
        private ICameraMainService _mainService;
        private PixelPerfectCamera _camera;
        private int2 _initialResolution;
        private bool _startsWide;
        private bool _pickupZoomToggled;
        private bool _pending;

        [Inject]
        public void Construct(ICameraMainService mainService)
        {
            _mainService = mainService;
        }

        public void SetStartingMode(CameraMode mode)
        {
            _startsWide = mode == CameraMode.Wide;
            _pending = true;
            ApplyZoom();
        }

        public void ToggleZoom()
        {
            _pickupZoomToggled = _pickupZoomToggled == false;
            _pending = true;
            ApplyZoom();
        }

        private void LateUpdate()
        {
            if (_pending) ApplyZoom();
        }

        private void ApplyZoom()
        {
            if (_camera == false)
            {
                if (_mainService?.Get() is not UnityCamera camera) return;

                _camera = camera.OriginalCamera.GetComponent<PixelPerfectCamera>();

                if (_camera == false) return;

                _initialResolution = new int2(
                    _camera.refResolutionX, _camera.refResolutionY);
            }

            float scale = _startsWide != _pickupZoomToggled ? 2 : 1;

            _camera.refResolutionX = Mathf.CeilToInt(_initialResolution.x * scale);
            _camera.refResolutionY = Mathf.CeilToInt(_initialResolution.y * scale);
            _pending = false;
        }
    }
}
