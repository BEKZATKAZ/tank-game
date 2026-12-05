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
        private int _zoomOutSteps;
        private bool _pending;

        [Inject]
        public void Construct(ICameraMainService mainService)
        {
            _mainService = mainService;
        }

        public void ZoomIn() => ChangeZoom(-1);
        public void ZoomOut() => ChangeZoom(1);

        private void ChangeZoom(int steps)
        {
            _zoomOutSteps += steps;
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

            float scale = math.clamp(math.pow(2, _zoomOutSteps), 0.5f, 2);

            _camera.refResolutionX = Mathf.CeilToInt(_initialResolution.x * scale);
            _camera.refResolutionY = Mathf.CeilToInt(_initialResolution.y * scale);
            _pending = false;
        }
    }
}
