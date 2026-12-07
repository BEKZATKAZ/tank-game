using Tanks.Shared.Messaging;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.GameModes.DangerZone
{
    public sealed class DangerZoneBehaviour :
        NetworkBehaviourExtended, IDangerZoneBehaviour, IMessageSender
    {
        [Inject] private readonly IMessageBus _bus;

        public Rect CurrentState { get; private set; }

        public void SetCurrentState(Rect rect)
        {
            CurrentState = rect;
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        public void StartShrinkingClientRpc(DangerZoneStarted message)
        {
            EmitMessage(message);
            _bus.Publish(message, this);
        }
    }
}
