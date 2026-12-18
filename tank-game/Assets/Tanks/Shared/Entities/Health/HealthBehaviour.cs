using Tanks.Shared.Messaging;
using Tanks.Utils;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Entities.Health
{
    public struct HealthDespawned
    {
    }

    public struct Died
    {
        public IEntityBehaviour Target;
        public IEntityBehaviour From;
        public IEntityBehaviour Assistant;
        public float2 WorldPosition;
    }

    public struct HealthChangedFromServer
    {
        public IEntityBehaviour Target;
        public IEntityBehaviour From;
        public HealthState OldState;
        public HealthState AuthoritativeState;
        public HealthEventId EventId;
        public uint Damage;
    }

    public interface IHealthBehaviour : INetworkBehaviourExtended
    {
        IEntityBehaviour Entity { get; }
        IReadOnlyBindableProperty<HealthState> ServerState { get; }

        uint InitialHealth { get; }
        bool CanHeal { get; set; }

        void UpdateStateEveryoneRpc(
            HealthState state,
            EntityId from = default,
            HealthEventId eventId = default,
            EntityId assistant = default);
    }

    [RequireComponent(typeof(EntityBehaviour))]
    public class HealthBehaviour : NetworkBehaviourExtended, IHealthBehaviour, IMessageSender
    {
        [SerializeField] private ushort _initialHealth = 100;
        [SerializeField] private bool _despawnOnZeroHealth = true;

        [Inject] private readonly IMessageBus _bus;
        [Inject] private readonly IEntityService _entityService;

        public IEntityBehaviour Entity { get; private set; }
        public bool CanHeal { get; set; } = true;

        public IReadOnlyBindableProperty<HealthState> ServerState => _serverState;
        public uint InitialHealth => _initialHealth;
        protected virtual bool HasInfiniteHealth => false;

        private readonly BindableProperty<HealthState> _serverState = new();

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        public void UpdateStateEveryoneRpc(
            HealthState newState,
            EntityId from = default,
            HealthEventId eventId = default,
            EntityId assistant = default)
        {
            HealthState oldState = _serverState.Value;

            // Avoid constant reduntant updates
            if (oldState.Equals(newState)) return;

            uint damage = newState.Current < oldState.Current
                ? (uint)((long)oldState.Current - newState.Current)
                : 0;

            if (HasInfiniteHealth) newState = oldState;

            _serverState.Value = newState;
            IEntityBehaviour fromEntity = _entityService.GetById(from);

            HealthChangedFromServer message = new HealthChangedFromServer
            {
                EventId = eventId,
                Damage = damage,
                Target = Entity,
                From = fromEntity,
                OldState = oldState,
                AuthoritativeState = newState
            };

            EmitMessage(message);
            _bus.Publish(message, this);

            if (newState.Current > 0) return;

            Died died = new Died
            {
                Target = Entity,
                From = fromEntity,
                Assistant = _entityService.GetById(assistant),
                WorldPosition = Transform.WorldPosition
            };

            EmitMessage(died);
            _bus.Publish(died, this);

            if (_despawnOnZeroHealth && IsServer) NetworkObject.Despawn();
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            EmitMessage(new HealthDespawned());
        }

        protected override void Awake()
        {
            base.Awake();
            Entity = GetComponent<EntityBehaviour>();
            _serverState.Value = new HealthState(_initialHealth, _initialHealth);
        }
    }
}
