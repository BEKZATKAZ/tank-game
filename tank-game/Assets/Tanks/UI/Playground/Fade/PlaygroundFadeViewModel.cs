using System;
using Tanks.Client.Playground.Dialogs;
using Tanks.Shared.Messaging;
using Tanks.Utils;

namespace Tanks.UI.Playground.Fade
{
    public sealed class PlaygroundFadeViewModel :
        IViewModel,
        IMessageHandler<DialogSequenceStarted>,
        IMessageHandler<DialogSequenceEnded>,
        IDisposable
    {
        public PlaygroundFadeViewModel(IMessageBus bus)
        {
            _bus = bus;
            _bus.RegisterHandler<DialogSequenceStarted>(this);
            _bus.RegisterHandler<DialogSequenceEnded>(this);
        }

        public BindableProperty<bool> Visible { get; } = new BindableProperty<bool>();

        private readonly IMessageBus _bus;

        public void Dispose()
        {
            _bus.UnregisterHandler<DialogSequenceStarted>(this);
            _bus.UnregisterHandler<DialogSequenceEnded>(this);
        }

        public void Handle(DialogSequenceStarted message, IMessageSender sender)
        {
            Visible.Value = false;
        }

        public void Handle(DialogSequenceEnded message, IMessageSender sender)
        {
            Visible.Value = true;
        }
    }
}
