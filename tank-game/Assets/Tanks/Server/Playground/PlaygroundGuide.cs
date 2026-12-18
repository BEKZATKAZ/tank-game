using System;
using Tanks.Server.AI;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Messaging;
using Tanks.Shared.Playground;
using Tanks.Shared.Stats;
using Unity.Behavior;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Server.Playground
{
    public sealed class PlaygroundGuide :
        MonoBehaviour, IMessageSender, IMessageHandler<HealthChangedFromServer>,
        IMessageHandler<PlaygroundStartedFromServer>
    {
        [SerializeField, Min(1)] private int _damageToProvoke = 200;
        [SerializeField] private EntityBehaviour _entity;
        [SerializeField] private AgentNavigationComponent _navigation;
        [SerializeField] private BehaviorGraphAgent _agent;
        [SerializeField] private AgentGraphInitializer _graphInitializer;
        [SerializeField] private StatOwnerBehaviour _stats;

        private IMessageBus _bus;
        private uint _damageTaken;
        private bool _hasStarted;
        private bool _isAttacking;

        [Inject]
        public void Construct(IMessageBus bus)
        {
            _bus = bus;
            _bus.RegisterHandler<HealthChangedFromServer>(this);
            _bus.RegisterHandler<PlaygroundStartedFromServer>(this);
        }

        public void Handle(PlaygroundStartedFromServer message, IMessageSender sender)
        {
            if (_entity.IsServer == false || _hasStarted) return;

            _hasStarted = true;

            foreach (StatType type in Enum.GetValues(typeof(StatType)))
            {
                if (type == StatType.Speed || type == StatType.Defense) continue;

                _stats.AddStat(type, StatValueType.Flat, _stats.GetMaximum(type));
            }
        }

        public void Handle(HealthChangedFromServer message, IMessageSender sender)
        {
            if (_entity.IsServer == false || _isAttacking ||
                ReferenceEquals(message.Target, _entity) == false ||
                message.Damage == 0)
            {
                return;
            }

            NetworkObject attacker = message.From?.GetBehaviour<NetworkObject>();

            if (attacker == false || attacker.IsPlayerObject == false) return;

            uint remaining = (uint)_damageToProvoke - _damageTaken;

            if (message.Damage < remaining)
            {
                _damageTaken += message.Damage;
                return;
            }

            _isAttacking = true;
            _bus.Publish(new GuideAttackStarted(), this);
            _navigation.HoldPosition();
            _graphInitializer.AssignGraph(_agent);
            _agent.SetVariableValue("Target", attacker.transform);
            _agent.Start();
        }

        private void OnDestroy()
        {
            _bus?.UnregisterHandler<HealthChangedFromServer>(this);
            _bus?.UnregisterHandler<PlaygroundStartedFromServer>(this);
        }
    }
}
