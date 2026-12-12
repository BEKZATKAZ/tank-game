using Cysharp.Threading.Tasks;
using System;
using Tanks.Client.Bootstrap;
using Tanks.Client.Input;
using Tanks.Shared;
using Tanks.Shared.GameModes;
using Tanks.Shared.Input;
using Tanks.Shared.Messaging;

namespace Tanks.Client.GameModes
{
    public sealed class GameplayInputActivator :
        NetworkComponent<IGameModeBehaviourService>,
        INetworkMessageHandler<RoundEnded>,
        IMessageHandler<GameStartedFromClient>
    {
        public GameplayInputActivator(
            IInputService<ManualDriveInput> driveInput,
            IInputService<TurretInput> turretInput,
            IInputService<ItemInput> itemInput,
            IMessageBus bus)
        {
            _driveInput = driveInput;
            _turretInput = turretInput;
            _itemInput = itemInput;
            _bus = bus;
            _bus.RegisterHandler<GameStartedFromClient>(this);
        }

        private readonly IInputService<ManualDriveInput> _driveInput;
        private readonly IInputService<TurretInput> _turretInput;
        private readonly IInputService<ItemInput> _itemInput;
        private readonly IMessageBus _bus;

        public void Dispose()
        {
            _bus.UnregisterHandler<GameStartedFromClient>(this);
        }

        public void Handle(RoundEnded message)
        {
            _driveInput.Disable();
            _turretInput.Disable();
            _itemInput.Disable();
        }

        public async void Handle(GameStartedFromClient message, IMessageSender sender)
        {
            await UniTask.Delay(TimeSpan.FromSeconds(message.AdaptedStartDelaySeconds));

            _driveInput.Enable();
            _turretInput.Enable();
            _itemInput.Enable();
        }

        protected override void OnInitialize()
        {
            Behaviour.RegisterMessageHandler(this);
        }
    }
}
