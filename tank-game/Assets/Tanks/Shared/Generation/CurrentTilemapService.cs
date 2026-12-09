using System;
using Tanks.Shared.Messaging;

namespace Tanks.Shared.Generation
{
    public sealed class CurrentTilemapService :
        ICurrentTilemapService, IMessageHandler<TilemapGenerated>, IDisposable
    {
        public CurrentTilemapService(IMessageBus bus)
        {
            _bus = bus;
        }

        private readonly IMessageBus _bus;

        public TilemapGenerated? Current { get; private set; }

        public void Subscribe() => _bus.RegisterHandler<TilemapGenerated>(this);

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            Current = message;
        }

        public void Dispose() => _bus.UnregisterHandler<TilemapGenerated>(this);
    }
}
