using Cysharp.Threading.Tasks;
using System;
using System.Linq;
using Tanks.Client.Input;
using Tanks.Shared.Input;
using Tanks.Shared.Messaging;
using Tanks.Shared.Playground.Dialogs;
using UnityEngine;
using UnityEngine.Events;
using VContainer;

namespace Tanks.Client.Playground.Dialogs
{
    public sealed class ClientDialogSequence : MonoBehaviour, IMessageSender
    {
        [SerializeField] private ClientDialog[] _sequence;
        [SerializeField] private UnityEvent _onEnded;
        [SerializeField] private UnityEvent _onCompleted;

        [Inject] private readonly IMessageBus _bus;
        [Inject] private readonly IInputService<ManualDriveInput> _driveInput;
        [Inject] private readonly IInputService<TurretInput> _turretInput;
        [Inject] private readonly IInputService<ItemInput> _itemInput;

        private DialogSequenceBehaviour _behaviour;
        private ClientDialog _current;

        public const ushort INPUT_HANDLE = 350;

        private void Start()
        {
            _behaviour = GetComponentInParent<DialogSequenceBehaviour>();
            _behaviour.DialogChanged += OnDialogChanged;
            _behaviour.SequenceEnded += OnSequenceEnded;

            ManageInputs(false);
        }

        private void ManageInputs(bool enable)
        {
            if (enable)
            {
                _driveInput.Enable(INPUT_HANDLE);
                _turretInput.Enable(INPUT_HANDLE);
                _itemInput.Enable(INPUT_HANDLE);
                return;
            }

            _driveInput.Disable(INPUT_HANDLE);
            _turretInput.Disable(INPUT_HANDLE);
            _itemInput.Disable(INPUT_HANDLE);
        }

        private void OnSequenceEnded()
        {
            if (_behaviour.IsServer) return;

            ManageInputs(true);
            _onEnded?.Invoke();

            if (_behaviour.IsCancelled == false) _onCompleted?.Invoke();

            _bus.Publish(new DialogSequenceEnded
            {
                Behaviour = _behaviour
            }, this);
        }

        private async void OnDialogChanged(string key)
        {
            if (_behaviour.IsServer) return;

            _current = _sequence.FirstOrDefault(x => x.Key == key);

            ManageInputs(false);

            _bus.Publish(new DialogSequenceStarted
            {
                Behaviour = _behaviour
            }, this);

            if (_current != null)
            {
                _current.OnStart?.Invoke();

                if (_current.DelaySeconds > 0)
                {
                    await UniTask.Delay(TimeSpan.FromSeconds(_current.DelaySeconds));
                }
            }

            if (_behaviour.IsCancelled) return;

            _bus.Publish(new DialogRequested
            {
                Key = key,
                Behaviour = _behaviour
            }, this);
        }
    }
}
