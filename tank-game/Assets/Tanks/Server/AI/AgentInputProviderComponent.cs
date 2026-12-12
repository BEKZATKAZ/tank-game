using Tanks.Shared.Input;
using UnityEngine;

namespace Tanks.Server.AI
{
    public sealed class AgentInputProviderComponent :
        MonoBehaviour,
        IInputProviderComponent<ManualDriveInput>,
        IInputProviderComponent<TurretInput>,
        IInputWriterComponent<ManualDriveInput>,
        IInputWriterComponent<TurretInput>
    {
        public InputScheme CurrentScheme => InputScheme.Gamepad;

        private ManualDriveInput _drive;
        private TurretInput _turret;

        ManualDriveInput IInputProviderComponent<ManualDriveInput>.Read()
        {
            return _drive;
        }

        TurretInput IInputProviderComponent<TurretInput>.Read()
        {
            return _turret;
        }

        void IInputWriterComponent<ManualDriveInput>.Write(ManualDriveInput input)
        {
            _drive = input;
        }

        void IInputWriterComponent<TurretInput>.Write(TurretInput input)
        {
            _turret = input;
        }
    }
}
