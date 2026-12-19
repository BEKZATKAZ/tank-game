using System;
using Tanks.Shared.Messaging;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Playground.Dialogs
{
    public sealed class DialogSequenceBehaviour :
        NetworkBehaviourExtended, IMessageHandler<GuideAttackStarted>
    {
        [SerializeField] private string[] _sequence;

        public event Action<string> DialogChanged;
        public event Action SequenceEnded;
        public bool IsCancelled { get; private set; }

        [Inject] private readonly IMessageBus _bus;
        private int _currentIndex = -1;
        private bool _isListening;

        protected override void OnInitialize()
        {
            if (IsServer == false) return;

            _bus.RegisterHandler<GuideAttackStarted>(this);
            _isListening = true;
        }

        public override void OnDestroy()
        {
            if (_isListening) _bus.UnregisterHandler<GuideAttackStarted>(this);

            base.OnDestroy();
        }

        public void Handle(GuideAttackStarted message, IMessageSender sender)
        {
            IsCancelled = true;

            if (_currentIndex < 0 || _currentIndex == int.MaxValue) return;

            _currentIndex = int.MaxValue;
            EndSequenceEveryoneRpc(true);
        }

        private void NextOnServer()
        {
            if (IsCancelled || _currentIndex == int.MaxValue) return;

            if (_currentIndex >= _sequence.Length - 1)
            {
                _currentIndex = int.MaxValue;
                EndSequenceEveryoneRpc(false);
                return;
            }

            SetDialogEveryoneRpc(_sequence[++_currentIndex]);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void SetDialogEveryoneRpc(string key)
        {
            DialogChanged?.Invoke(key);
        }

        [Rpc(SendTo.Everyone, InvokePermission = RpcInvokePermission.Server)]
        private void EndSequenceEveryoneRpc(bool cancelled)
        {
            IsCancelled = cancelled;
            SequenceEnded?.Invoke();
        }

        [Rpc(SendTo.Server)]
        public void RequestNextServerRpc()
        {
            NextOnServer();
        }

        public void StartDialogOnServer()
        {
            if (IsCancelled) return;

            _currentIndex = -1;
            NextOnServer();
        }
    }
}
