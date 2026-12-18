using Cysharp.Threading.Tasks;
using System;
using Tanks.Audio;
using Tanks.Client.Input;
using Tanks.Client.Rendering;
using Tanks.Shared;
using Tanks.Shared.Adapters;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Generation;
using Tanks.Shared.Input;
using UnityEngine;

namespace Tanks.Client.Bootstrap
{
    public sealed class CameraSetup :
        NetworkComponent<GameStartBehaviour>,
        INetworkMessageHandler<TilemapGenerated>,
        INetworkMessageHandler<GameStartedFromClient>
    {
        public CameraSetup(
            IAudioPlayer audioPlayer,
            ICameraMainService camera,
            ICameraFollowService follow,
            IInputService<ManualDriveInput> driveInput,
            IInputService<TurretInput> turretInput,
            IInputService<ItemInput> itemInput)
        {
            _audioPlayer = audioPlayer;
            _camera = camera;
            _follow = follow;
            _driveInput = driveInput;
            _turretInput = turretInput;
            _itemInput = itemInput;
        }

        public const ushort INPUT_HANDLE = 5290;

        private readonly IAudioPlayer _audioPlayer;
        private readonly ICameraMainService _camera;
        private readonly ICameraFollowService _follow;
        private readonly IInputService<ManualDriveInput> _driveInput;
        private readonly IInputService<TurretInput> _turretInput;
        private readonly IInputService<ItemInput> _itemInput;

        private Bounds _mapBounds;

        public void Handle(TilemapGenerated message)
        {
            _mapBounds = message.Bounds;
            _driveInput.Disable(INPUT_HANDLE);
            _turretInput.Disable(INPUT_HANDLE);
            _itemInput.Disable(INPUT_HANDLE);
        }

        public async void Handle(GameStartedFromClient message)
        {
            var player = Behaviour.NetworkManager.LocalClient.PlayerObject;

            _audioPlayer.SetDefault(_camera.Get().BodyTransform);
            _follow.SetBounds(_mapBounds);
            _follow.SetFollowTarget(new UnityTransform(player.transform), instant: true);

            await UniTask.Delay(TimeSpan.FromSeconds(message.AdaptedStartDelaySeconds));

            _driveInput.Enable(INPUT_HANDLE);
            _turretInput.Enable(INPUT_HANDLE);
            _itemInput.Enable(INPUT_HANDLE);
        }

        protected override void OnInitialize()
        {
            Behaviour.RegisterMessageHandler<TilemapGenerated>(this);
            Behaviour.RegisterMessageHandler<GameStartedFromClient>(this);
        }
    }
}
