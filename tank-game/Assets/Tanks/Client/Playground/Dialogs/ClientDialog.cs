using System;
using UnityEngine.Events;

namespace Tanks.Client.Playground.Dialogs
{
    [Serializable]
    public class ClientDialog
    {
        public string Key;
        public float DelaySeconds = 1;
        public UnityEvent OnStart;
    }
}
