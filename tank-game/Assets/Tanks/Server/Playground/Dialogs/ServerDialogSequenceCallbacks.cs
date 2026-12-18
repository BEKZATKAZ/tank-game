using System;
using System.Collections.Generic;
using System.Linq;
using Tanks.Shared.Playground.Dialogs;
using UnityEngine;
using UnityEngine.Events;

namespace Tanks.Server.Playground.Dialogs
{
    [Serializable]
    public class ServerDialogCallback
    {
        public string Key;
        public UnityEvent Callback;
    }

    public sealed class ServerDialogSequenceCallbacks : MonoBehaviour
    {
        [SerializeField] private ServerDialogCallback[] _startCallbacks;
        [SerializeField] private UnityEvent _onEnded;

        private DialogSequenceBehaviour _behaviour;

        private void Awake()
        {
            _behaviour = GetComponentInParent<DialogSequenceBehaviour>();
            _behaviour.DialogChanged += OnDialogChanged;
            _behaviour.SequenceEnded += OnSequenceEnded;
        }

        private void OnDialogChanged(string key)
        {
            _startCallbacks.FirstOrDefault(x => x.Key == key)?.Callback?.Invoke();
        }

        private void OnSequenceEnded()
        {
            if (_behaviour.IsCancelled == false) _onEnded?.Invoke();
        }
    }
}
