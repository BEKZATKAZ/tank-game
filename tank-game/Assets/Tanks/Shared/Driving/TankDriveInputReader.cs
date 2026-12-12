using Tanks.Shared.Input;

namespace Tanks.Shared.Driving
{
    public sealed class TankDriveInputReader : NetworkComponent<ITankDriveBehaviour>
    {
        public TankDriveInputReader(DirectionalDriveResolverService resolver)
        {
            _resolver = resolver;
        }

        private readonly DirectionalDriveResolverService _resolver;
        private IInputProviderComponent<ManualDriveInput> _input;

        private void Run(float deltaTime)
        {
            if (_input is null) return;

            ManualDriveInput input = _input.Read();

            if (input.IsModern)
            {
                input = _resolver.Resolve(
                    input.Direction, Transform.WorldRotation.Degrees,
                    input.TurnInPlace, input.Reverse, deltaTime, Behaviour.TurnRate);
            }

            Behaviour.Tick(input.Throttle, input.Steering, deltaTime);
        }

        protected override void OnUpdate(float deltaTime)
        {
            if (Behaviour.IsServer == false) Run(deltaTime);
        }

        protected override void OnTick(int tick, float tickDelta)
        {
            if (Behaviour.IsServer) Run(tickDelta);
        }

        protected override void OnInitialize()
        {
            if (Behaviour.IsOwner == false)
            {
                IsEnabled = false;
                return;
            }

            _input = Behaviour.GetBehaviour<IInputProviderComponent<ManualDriveInput>>();

            if (_input is null) IsEnabled = false;
        }
    }
}
