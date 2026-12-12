using Cysharp.Threading.Tasks;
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
        public int BehaviourCountPerInstance;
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
        public event Action<ItemRemoved> ItemRemoved;

        public IEntityBehaviour Entity { get; private set; }
        public IEnumerable<ItemIdentifier> Items => _items.Keys;
        public SpriteRenderer Accent => _accent;

        private readonly Dictionary<ItemIdentifier, PickedUpItemEntry> _items = new();

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void PickupItemClientRpc(ItemIdentifier id, PickupId pickupId, int slot)
        {
            if (_database is null) PickupItemFromServer(id, pickupId, slot).Forget();
            else PickupItem(_database.Get(id), pickupId, slot < 0 ? null : slot);
        }

        private async UniTaskVoid PickupItemFromServer(
            ItemIdentifier id, PickupId pickupId, int slot)
        {
            // Done in case the RPC method is called before the dependency injection
            while (_database is null)
            {
                await UniTask.Yield();
                if (this == false) return;
            }

            PickupItem(_database.Get(id), pickupId, slot < 0 ? null : slot);
        }

        private void PickupItem(IItemConfig item, in PickupId pickupId, int? slot)
        {
            IReadOnlyList<Type> types = _database.GetBehaviourTypes(item.Identifier);
            _items.TryGetValue(item.Identifier, out PickedUpItemEntry entry);

            List<ItemBehaviourBase> newBehaviours = new(types.Count);

            for (int i = 0; i < types.Count; i++)
            {
                ItemBehaviourBase behaviour = (ItemBehaviourBase)_resolver
                    .CreateInjected(types[i]);

                behaviour.Initialize(this, item);
                newBehaviours.Add(behaviour);
            }

            List<ItemBehaviourBase> behaviours = entry.Behaviours ?? new();
            behaviours.AddRange(newBehaviours);

            _items[item.Identifier] = new PickedUpItemEntry
            {
                BehaviourCountPerInstance = types.Count,
                InstanceCount = entry.InstanceCount + 1,
                Behaviours = behaviours
            };

            ItemPickedUp message = new ItemPickedUp
            {
                ActiveSlot = slot,
                Owner = this,
                ItemConfig = item,
                ItemId = item.Identifier,
                PickupId = pickupId
            };

            PickedUp?.Invoke(message);
            EmitMessage(message);
            _bus.Publish(message, this);

            if (IsServer)
            {
                PickupItemClientRpc(item.Identifier, pickupId, slot ?? -1);
            }

            foreach (ItemBehaviourBase behaviour in newBehaviours)
            {
                try { behaviour.OnPickup(); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public void PickupItem(IItemConfig item, in PickupId pickupId)
        {
            int? slot = item.Category is ItemCategory.Active
                ? GetComponent<Active.ActiveItemOwnerBehaviour>()?.GetPickupSlot()
                : null;

            PickupItem(item, pickupId, slot);
        }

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

        public void RemoveItem(IItemConfig item)
        {
            if (_items.TryGetValue(item.Identifier, out PickedUpItemEntry entry) == false) return;

            if (--entry.InstanceCount == 0) _items.Remove(item.Identifier);
            else _items[item.Identifier] = entry;

            for (int i = 0; i < entry.BehaviourCountPerInstance; i++)
            {
                try { entry.Behaviours[^1].OnDestroy(); }
                catch (Exception ex) { Debug.LogException(ex); }

                entry.Behaviours.RemoveAt(entry.Behaviours.Count - 1);
            }

            ItemRemoved message = new ItemRemoved
            {
                Owner = this,
                ItemConfig = item,
                ItemId = item.Identifier
            };

            ItemRemoved?.Invoke(message);
            EmitMessage(message);
            _bus.Publish(message, this);
        }

        public override void OnTick(int tick, float tickDelta)
        {
            foreach (ItemBehaviourBase behaviour in GetAllBehaviours())
            {
                try { behaviour.OnTick(tick, tickDelta); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public override void OnDestroy()
        {
            _bus?.UnregisterHandler<HealthChangedFromServer>(this);
            _bus?.UnregisterHandler<WeaponUsed>(this);

            foreach (ItemBehaviourBase behaviour in GetAllBehaviours())
            {
                try { behaviour.OnDestroy(); }
                catch (Exception ex) { Debug.LogException(ex); }
            }

            _items.Clear();
            base.OnDestroy();
        }

        protected override void OnInitialize()
        {
            Entity = GetComponent<EntityBehaviour>();
            _bus.RegisterHandler<HealthChangedFromServer>(this);
            _bus.RegisterHandler<WeaponUsed>(this);
        }
    }
}
