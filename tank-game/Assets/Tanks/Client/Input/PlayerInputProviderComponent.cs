using NaughtyAttributes;
using Tanks.Shared.Input;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Client.Input
{
    public sealed class PlayerInputProviderComponent :
        MonoBehaviour,
        IInputProviderComponent<ManualDriveInput>,
        IInputProviderComponent<TurretInput>,
        IInputProviderComponent<ItemInput>
    {
        InputScheme IInputProviderComponent<ManualDriveInput>.CurrentScheme => _driveInput.CurrentScheme;
        InputScheme IInputProviderComponent<TurretInput>.CurrentScheme => _turretInput.CurrentScheme;
        InputScheme IInputProviderComponent<ItemInput>.CurrentScheme => _itemInput.CurrentScheme;

        [SerializeField, Required]
        private NetworkObject _networkObject;

        private IInputService<ManualDriveInput> _driveInput;
        private IInputService<TurretInput> _turretInput;
        private IInputService<ItemInput> _itemInput;

        [Inject]
        public void Construct(
            IInputService<ManualDriveInput> driveInput,
            IInputService<TurretInput> turretInput,
            IInputService<ItemInput> itemInput)
        {
            _driveInput = driveInput;
            _turretInput = turretInput;
            _itemInput = itemInput;
        }

        ManualDriveInput IInputProviderComponent<ManualDriveInput>.Read()
        {
            if (_networkObject == false || _networkObject.IsOwner == false) return default;
            return _driveInput?.Read() ?? default;
        }

        TurretInput IInputProviderComponent<TurretInput>.Read()
        {
            if (_networkObject == false || _networkObject.IsOwner == false) return default;
            return _turretInput?.Read() ?? default;
        }

        ItemInput IInputProviderComponent<ItemInput>.Read()
        {
            if (_networkObject == false || _networkObject.IsOwner == false) return default;
            return _itemInput?.Read() ?? default;
        }
    }
}
