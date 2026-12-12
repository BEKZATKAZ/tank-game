using System;
using Tanks.Audio;
using Tanks.Shared;
using Tanks.Shared.Input;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Messaging;

namespace Tanks.Client.Items
{
    public sealed class ActiveItemUser :
        NetworkComponent<IActiveItemOwnerBehaviour>,
        INetworkMessageHandler<ActiveItemUsed>,
        INetworkMessageHandler<ActiveItemDropped>,
        IMessageSender
    {
        public ActiveItemUser(IAudioPlayer audioPlayer, IMessageBus bus)
        {
            _audioPlayer = audioPlayer;
            _bus = bus;
        }

        private readonly IAudioPlayer _audioPlayer;
        private readonly IMessageBus _bus;
        private IInputProviderComponent<ItemInput> _input;

        private void TryUse()
        {
            bool succeeded = Behaviour.RequestUsingSelectedAsClient();

            _audioPlayer.PlayOneShot(succeeded
                ? "event:/SFX/Items/Active/Use/Prediction"
                : "event:/SFX/Items/Active/Fail");

            if (succeeded) return;

            _bus.Publish(new ActiveItemUseFailed
            {
                Owner = Behaviour,
                SlotIndex = Behaviour.SelectedItemIndex
            }, this);
        }

        public void Handle(ActiveItemUsed message)
        {
            string path = message.Config.Tier switch
            {
                ItemTier.Uncommon or ItemTier.Rare => "event:/SFX/Items/Active/Use/Uncommon",
                ItemTier.Epic => "event:/SFX/Items/Active/Use/Epic",
                ItemTier.Unstable => "event:/SFX/Items/Active/Use/Unstable",
                ItemTier.Legendary => "event:/SFX/Items/Active/Use/Legendary",
                _ => throw new NotImplementedException()
            };

            _audioPlayer.PlayOneShotAttached(path, Transform,
                useDefault: Behaviour.ItemOwner.Entity.IsPossessed);
        }

        public void Handle(ActiveItemDropped message)
        {
            if (Behaviour.ItemOwner.Entity.IsPossessed == false) return;
            string path = "event:/SFX/Items/Active/Discard";
            _audioPlayer.PlayOneShot(path);
        }

        protected override void OnInitialize()
        {
            if (Behaviour.IsOwner)
            {
                _input = Behaviour.GetBehaviour<IInputProviderComponent<ItemInput>>();
            }

            Behaviour.RegisterMessageHandler<ActiveItemUsed>(this);
            Behaviour.RegisterMessageHandler<ActiveItemDropped>(this);
        }

        protected override void OnUpdate(float deltaTime)
        {
            if (Behaviour.IsOwner == false) return;

            ItemInput input = _input.Read();

            if (input.SelectionIndex.HasValue)
            {
                Behaviour.SelectItem(input.SelectionIndex.Value);
            }

            int count = Behaviour.SlotCount;

            if (input.SelectionIndexOffset != 0 && count > 0)
            {
                int offset = input.SelectionIndexOffset % count;
                int index = Behaviour.SelectedItemIndex + offset;

                Behaviour.SelectItem((index + count) % count);
            }

            if (input.WasUsePressed) TryUse();
            else if (input.WasDropPressed) Behaviour.DropSelectedItem();
        }
    }
}
