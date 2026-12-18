using Tanks.Client.Rendering;
using Tanks.Shared.Adapters;
using Tanks.Shared.Driving;
using UnityEngine;
using VContainer;

namespace Tanks.Client.Playground
{
    public sealed class PlaygroundCameraArea : MonoBehaviour
    {
        private ICameraFollowService _cameraFollow;
        private ITransform _transform;
        private ITransform _player;

        [Inject]
        public void Construct(ICameraFollowService cameraFollow)
        {
            _cameraFollow = cameraFollow;
        }

        private void Awake()
        {
            _transform = new UnityTransform(transform);
        }

        private void OnDisable()
        {
            if (_player is not { IsValid: true }) return;
            _cameraFollow?.SetFollowTarget(_player, instant: false);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision.TryGetComponent(out ITankDriveBehaviour player) == false) return;
            if (player.IsLocalPlayer == false) return;

            _player = player.Transform;
            _cameraFollow?.SetFollowTarget(_transform, instant: false);
        }

        private void OnTriggerExit2D(Collider2D collision)
        {
            if (collision.TryGetComponent(out ITankDriveBehaviour player) == false) return;
            if (player.IsLocalPlayer == false) return;

            _player = null;
            _cameraFollow?.SetFollowTarget(player.Transform, instant: false);
        }
    }
}
