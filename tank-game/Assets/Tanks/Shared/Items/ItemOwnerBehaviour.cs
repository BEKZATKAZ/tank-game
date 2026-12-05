using System;
using System.Collections.Generic;
using System.Linq;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Messaging;
using Tanks.Shared.Weapons;
using Tanks.Utils;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Items
{
    public struct PickedUpItemEntry
    {
        public int InstanceCount;
        public List<ItemBehaviourBase> Behaviours;
    }

    [RequireComponent(typeof(EntityBehaviour))]
    public sealed class ItemOwnerBehaviour :
        NetworkBehaviourExtended,
        IItemOwnerBehaviour,
        IMessageHandler<HealthChangedFromServer>,
        IMessageHandler<WeaponUsed>,
        IMessageSender
    {
        [SerializeField] private SpriteRenderer _accent;

        [Inject] private readonly IItemDatabase _database;
        [Inject] private readonly IObjectResolver _resolver;
        [Inject] private readonly IMessageBus _bus;

        public event Action<ItemPickedUp> PickedUp;

        public IEntityBehaviour Entity { get; private set; }
        public IEnumerable<ItemIdentifier> Items => _items.Keys;
        public SpriteRenderer Accent => _accent;

        private readonly Dictionary<ItemIdentifier, PickedUpItemEntry> _items = new();

        public IEnumerable<ItemBehaviourBase> GetAllBehaviours()
        {
            foreach (PickedUpItemEntry entry in _items.Values)
            {
                foreach (ItemBehaviourBase behaviour in entry.Behaviours)
                {
                    yield return behaviour;
                }
            }
        }

        public int GetInstanceCountOf(in ItemIdentifier id)
        {
            return _items.TryGetValue(id, out PickedUpItemEntry item) ? item.InstanceCount : 0;
        }

        public IEnumerable<ItemBehaviourBase> GetBehavioursOf(ItemIdentifier id)
        {
            return _items.TryGetValue(id, out PickedUpItemEntry item)
                ? item.Behaviours
                : Enumerable.Empty<ItemBehaviourBase>();
        }

        public void Handle(HealthChangedFromServer message, IMessageSender sender)
        {
            if (message.Target != Entity) return;

            foreach (ItemBehaviourBase behaviour in GetAllBehaviours())
            {
                try
                {
                    behaviour.OnHealthChanged(
                        message.From, message.OldState, message.AuthoritativeState);
                }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void Handle(WeaponUsed message, IMessageSender sender)
        {
            if (message.Owner.Entity != Entity) return;

            foreach (ItemBehaviourBase behaviour in GetAllBehaviours())
            {
                try { behaviour.OnFire(message); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void PickupItem(IItemConfig item, in PickupId pickupId)
        {
            int? slot = item.Category == ItemCategory.Active
                ? GetComponent<Active.ActiveItemOwnerBehaviour>()?.GetPickupSlot()
                : null;

            PickupItem(item, pickupId, slot);
        }

        private void PickupItem(IItemConfig item, in PickupId pickupId, int? slot)
        {
            IReadOnlyList<Type> types = _database.GetBehaviourTypes(item.Identifier);
            _items.TryGetValue(item.Identifier, out PickedUpItemEntry entry);

            List<ItemBehaviourBase> newBehaviours =
                new List<ItemBehaviourBase>(types.Count);

            for (int i = 0; i < types.Count; i++)
            {
                ItemBehaviourBase behaviour = (ItemBehaviourBase)_resolver
                    .CreateInjected(types[i]);

                behaviour.Initialize(this, item);
                newBehaviours.Add(behaviour);
            }

            List<ItemBehaviourBase> behaviours =
                entry.Behaviours ?? new List<ItemBehaviourBase>();

            behaviours.AddRange(newBehaviours);

            _items[item.Identifier] = new PickedUpItemEntry
            {
                InstanceCount = entry.InstanceCount + 1,
                Behaviours = behaviours
            };

            ItemPickedUp message = new ItemPickedUp
            {
                ActiveSlot = slot,
                NewBehaviours = item.Category == ItemCategory.Active
                    ? newBehaviours
                    : null,
                Owner = this,
                ItemConfig = item,
                ItemId = item.Identifier,
                PickupId = pickupId
            };

            PickedUp?.Invoke(message);

            EmitMessage(message);

            _bus.Publish(message, this);

            if (IsServer) PickupItemClientRpc(item.Identifier, pickupId, slot ?? -1);

            foreach (ItemBehaviourBase behaviour in newBehaviours)
            {
                try { behaviour.OnPickup(); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void PickupItemClientRpc(ItemIdentifier id, PickupId pickupId, int slot)
        {
            PickupItem(_database.Get(id), pickupId, slot < 0 ? null : slot);
        }

        public void RemoveActiveItem(
            IItemConfig item, IReadOnlyList<ItemBehaviourBase> behaviours)
        {
            if (_items.TryGetValue(item.Identifier, out PickedUpItemEntry entry) == false)
            {
                return;
            }

            foreach (ItemBehaviourBase behaviour in behaviours)
            {
                entry.Behaviours.Remove(behaviour);
            }

            entry.InstanceCount--;

            if (entry.InstanceCount == 0) _items.Remove(item.Identifier);
            else _items[item.Identifier] = entry;

            foreach (ItemBehaviourBase behaviour in behaviours)
            {
                try { behaviour.OnRemoved(); }
                catch (Exception ex) { Debug.LogException(ex); }
            }

            DestroyBehaviours(behaviours);
        }

        protected override void OnInitialize()
        {
            Entity = GetComponent<EntityBehaviour>();
            _bus.RegisterHandler<HealthChangedFromServer>(this);
            _bus.RegisterHandler<WeaponUsed>(this);
        }

        public override void OnDestroy()
        {
            _bus.UnregisterHandler<HealthChangedFromServer>(this);
            _bus.UnregisterHandler<WeaponUsed>(this);

            ItemBehaviourBase[] remaining = GetAllBehaviours().ToArray();

            _items.Clear();
            DestroyBehaviours(remaining);
            base.OnDestroy();
        }

        private static void DestroyBehaviours(IEnumerable<ItemBehaviourBase> behaviours)
        {
            foreach (ItemBehaviourBase behaviour in behaviours)
            {
                try { behaviour.OnDestroy(); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public override void OnTick(int tick, float tickDelta)
        {
            foreach (ItemBehaviourBase behaviour in GetAllBehaviours())
            {
                try { behaviour.OnTick(tick, tickDelta); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }
    }
}
