using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Tanks.Shared.GameModes.DangerZone
{
    public struct DangerZoneStarted : INetworkSerializeByMemcpy
    {
        public float2 StartSize;
        public int ServerTick;
    }

    public interface IDangerZoneBehaviour : INetworkBehaviourExtended
    {
        Rect CurrentState { get; }

        void SetCurrentState(Rect rect);
        void StartShrinkingClientRpc(DangerZoneStarted message);
    }
}
