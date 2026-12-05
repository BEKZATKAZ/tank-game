using NaughtyAttributes;
using Tanks.Shared.Items.Active;
using UnityEngine;
using VContainer;

namespace Tanks.Client.Items
{
    public sealed class ActiveItemVisuals : MonoBehaviour
    {
        [SerializeField, Required] private ParticleSystem _particleSystem;
        [SerializeField, Required] private ActiveItemOwnerBehaviour _owner;

        private IClientItemDatabase _itemDatabase;

        [Inject]
        public void Construct(IClientItemDatabase itemDatabase)
        {
            _itemDatabase = itemDatabase;
        }

        private void Awake()
        {
            _owner.ItemUsed += OnItemUsed;
        }

        private void OnItemUsed(ActiveItemUsed message)
        {
            IClientItemConfig config = _itemDatabase.Get(message.ItemId);

            ParticleSystem.MainModule main = _particleSystem.main;
            main.startColor = config.AccentColor;

            _particleSystem.Stop();
            _particleSystem.Play(withChildren: true);
        }
    }
}
