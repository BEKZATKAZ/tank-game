using Tanks.Shared;
using Tanks.Shared.Adapters;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using Unity.Mathematics;
using Unity.Netcode;
using UnityEngine;

namespace Tanks.Client.Items.Pickups
{
    public struct PickupAreaEntered
    {
        public ItemIdentifier ItemId;
        public PickupId PickupId;
        public ITransform PickupTransform;
    }

    public struct PickupAreaLeft
    {
        public PickupId PickupId;
    }

    public sealed class PickupArea : NetworkComponent<IPickupBehaviour>, IMessageSender
    {
        public PickupArea(IMessageBus bus)
        {
            _bus = bus;
        }

        private readonly IMessageBus _bus;

        private readonly Collider2D[] _colliderBuffer = new Collider2D[8];
        private bool _hasEntered;

        private void TryEnter()
        {
            if (_hasEntered) return;

            _bus.Publish(new PickupAreaEntered
            {
                ItemId = Behaviour.ItemId,
                PickupId = Behaviour.PickupId,
                PickupTransform = Transform
            }, this);

            _hasEntered = true;
        }

        private void TryLeave()
        {
            if (_hasEntered == false) return;
            _hasEntered = false;
            _bus.Publish(new PickupAreaLeft { PickupId = Behaviour.PickupId }, this);
        }

        protected override void OnDisable()
        {
            TryLeave();
        }

        protected override void OnTick(int tick, float tickDelta)
        {
            var localPlayer = NetworkManager.Singleton.LocalClient.PlayerObject;

            if (localPlayer == false)
            {
                TryLeave();
                return;
            }

            ContactFilter2D filter = new ContactFilter2D { layerMask = 1 << 3 };
            float2 origin = Transform.WorldPosition;
            float radius = 6;

            int count = Physics2D.OverlapCircle(origin, radius, filter, _colliderBuffer);

            for (int i = 0; i < count; i++)
            {
                Collider2D other = _colliderBuffer[i];
                if (localPlayer.gameObject != other.gameObject) continue;

                TryEnter();
                return;
            }

            TryLeave();
        }
    }
}