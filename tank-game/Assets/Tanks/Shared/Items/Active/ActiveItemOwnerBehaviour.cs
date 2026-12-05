using System;
using System.Collections.Generic;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Utils;
using Unity.Netcode;
using UnityEngine;

namespace Tanks.Shared.Items.Active
{
    [RequireComponent(typeof(ItemOwnerBehaviour))]
    public sealed class ActiveItemOwnerBehaviour :
        NetworkBehaviourExtended,
        IActiveItemOwnerBehaviour
    {
        [SerializeField, Range(1, 5)] private int _slotCount = 3;

        private BindableProperty<ActiveItemEntry[]> _activeItems;
        private IItemOwnerBehaviour _owner;
        private IReadOnlyList<ItemBehaviourBase>[] _slotBehaviours;

        public IReadOnlyBindableProperty<ActiveItemEntry[]> ActiveItems => _activeItems;
        public int SlotCount => _slotCount;
        public int SelectedItemIndex { get; private set; }

        private void OnItemPickedUp(ItemPickedUp message)
        {
            if (message.ItemConfig.Category is not ItemCategory.Active) return;

            OverrideItem(
                message.ActiveSlot ?? GetPickupSlot(), message.ItemConfig,
                message.NewBehaviours);
        }

        public int GetPickupSlot()
        {
            for (int i = 0; i < _slotCount; i++)
            {
                if (_activeItems.Value[i].Config is null) return i;
            }

            return SelectedItemIndex;
        }

        private void UseItem(ActiveItemEntry item)
        {
            IEnumerable<ItemBehaviourBase> behaviours =
                _slotBehaviours[Array.IndexOf(_activeItems.Value, item)] ??
                _owner.GetBehavioursOf(item.Config.Identifier);

            foreach (ItemBehaviourBase behaviour in behaviours)
            {
                if (behaviour is not ActiveItemBehaviourBase activeItemBehaviour) continue;
                try { activeItemBehaviour.OnActiveUse(); }
                catch (Exception ex) { Debug.LogError($"Using an active item failed: {ex}"); }
            }

            _activeItems.ForceRefresh();
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void UseSelectedServerRpc(
            int itemIndex, uint version, RpcParams rpcParams = default)
        {
            if (itemIndex < 0 || itemIndex >= _slotCount) return;

            ActiveItemEntry item = _activeItems.Value[itemIndex];
            if (item.Version != version || item.TryUse(Time.time) == false) return;

            SelectedItemIndex = itemIndex;
            UseItem(item);
            UseSelectedClientRpc(itemIndex, rpcParams.Receive.SenderClientId);
        }

        [Rpc(SendTo.NotServer, InvokePermission = RpcInvokePermission.Server)]
        private void UseSelectedClientRpc(int itemIndex, ulong requester)
        {
            ApplyConfirmedUse(itemIndex, requester == NetworkManager.LocalClientId,
                Time.time);
        }

        private void ApplyConfirmedUse(int itemIndex, bool wasPredicted, float now)
        {
            if (itemIndex < 0 || itemIndex >= _slotCount) return;

            ActiveItemEntry item = _activeItems.Value[itemIndex];
            if (item.Config is null) return;

            if (wasPredicted == false) item.RecordUse(now);

            UseItem(item);
        }

        public bool RequestUsingSelectedAsClient()
        {
            if (IsSpawned == false || IsServer || IsOwner == false) return false;

            int index = SelectedItemIndex;
            if (_activeItems.Value[index].TryUse(Time.time) == false) return false;

            _activeItems.ForceRefresh();
            UseSelectedServerRpc(index, _activeItems.Value[index].Version);
            return true;
        }

        public void SelectItem(int index)
        {
            if (index < 0 || index >= _slotCount || index == SelectedItemIndex) return;

            SelectedItemIndex = index;

            if (IsSpawned && IsOwner && IsServer == false) SelectItemServerRpc(index);
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        private void SelectItemServerRpc(int index)
        {
            if (index >= 0 && index < _slotCount) SelectedItemIndex = index;
        }

        public void OverrideItem(int index, IItemConfig item)
        {
            OverrideItem(index, item, null);
        }

        private void OverrideItem(
            int index, IItemConfig item, IReadOnlyList<ItemBehaviourBase> newBehaviours)
        {
            if (index < 0 || index >= _slotCount) return;

            ActiveItemEntry slot = _activeItems.Value[index];
            IItemConfig previousItem = slot.Config;
            IReadOnlyList<ItemBehaviourBase> previousBehaviours = _slotBehaviours[index];

            slot.Initialize(item);
            _slotBehaviours[index] = newBehaviours;

            if (previousBehaviours is not null)
            {
                _owner.RemoveActiveItem(previousItem, previousBehaviours);
            }

            _activeItems.ForceRefresh();
        }

        public override void OnDestroy()
        {
            base.OnDestroy();
            if (_owner is not null) _owner.PickedUp -= OnItemPickedUp;
        }

        protected override void OnInitialize()
        {
            _owner = GetComponent<ItemOwnerBehaviour>();
            _owner.PickedUp += OnItemPickedUp;

            ActiveItemEntry[] array = new ActiveItemEntry[_slotCount];

            for (int i = 0; i < _slotCount; i++)
            {
                array[i] = new ActiveItemEntry();
            }

            _slotBehaviours = new IReadOnlyList<ItemBehaviourBase>[_slotCount];
            _activeItems = new BindableProperty<ActiveItemEntry[]>(array);
        }
    }
}
