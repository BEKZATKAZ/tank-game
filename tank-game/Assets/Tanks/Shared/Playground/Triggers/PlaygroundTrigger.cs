using Tanks.Shared.Entities;
using Tanks.Shared.Items;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Events;

namespace Tanks.Shared.Playground.Triggers
{
    public enum TriggerEntities
    {
        Player,
        Other,
        Crate
    }

    [ExecuteInEditMode]
    public class PlaygroundTrigger : MonoBehaviour
    {
        [Header("Main ")]
        [SerializeField] private TriggerEntities _allowedEntities;
        [SerializeField, Range(0, 8)] private int _requiredEntities = 1;
        [SerializeField] private UnityEvent _onTrigger;

        [Header("Collision Box")]
        [SerializeField] private Vector2 _offset;
        [SerializeField] private Vector2 _size = Vector2.one;

        private Collider2D[] _buffer;
        private Transform _transform;

        protected virtual void OnTrigger(IEntityBehaviour entity) { }

        private bool IsValidCollision(Collider2D collision)
        {
            if (collision.TryGetComponent(out NetworkObject obj) == false) return false;

            return _allowedEntities switch
            {
                TriggerEntities.Player => obj.IsPlayerObject,
                TriggerEntities.Crate => collision.TryGetComponent(out ICrateBehaviour _),
                TriggerEntities.Other => true,
                _ => false
            };
        }

        private void Awake()
        {
            _buffer = new Collider2D[32];
            _transform = transform;
        }

        private void FixedUpdate()
        {
            Vector2 origin = (Vector2)_transform.position + _offset;

            int possibleCount = Physics2D.OverlapBox(origin, _size, 0, new ContactFilter2D
            {
                useLayerMask = true,
                layerMask = (1 << 3) | (1 << 6),
                useTriggers = false
            }, _buffer);

            int matchCount = 0;

            for (int i = 0; i < possibleCount; i++)
            {
                if (IsValidCollision(_buffer[i])) matchCount++;
            }

            if (matchCount != _requiredEntities) return;
            NetworkManager manager = NetworkManager.Singleton;

            if (manager == false) return;
            if ((manager.SpawnManager?.PlayerObjects?.Count ?? 0) == 0) return;

            try
            {
                for (int i = 0; i < possibleCount; i++)
                {
                    if (IsValidCollision(_buffer[i]) == false) continue;

                    IEntityBehaviour entity = _buffer[i].GetComponent<IEntityBehaviour>();
                    OnTrigger(entity);
                }

                _onTrigger?.Invoke();
            }
            finally
            {
                Destroy(gameObject);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmos()
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireCube(_transform.position + (Vector3)_offset, _size);
        }
#endif
    }
}
