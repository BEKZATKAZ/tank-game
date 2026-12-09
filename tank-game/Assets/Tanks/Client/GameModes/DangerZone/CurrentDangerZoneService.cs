using System;
using Tanks.Client.Bootstrap;
using Tanks.Shared.GameModes.DangerZone;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using UnityEngine;

namespace Tanks.Client.GameModes.DangerZone
{
    public sealed class CurrentDangerZoneService : ICurrentDangerZoneService,
        IMessageHandler<DangerZoneStarted>, IMessageHandler<TilemapGenerated>,
        IMessageHandler<GameStartedFromClient>, IDisposable
    {
        public CurrentDangerZoneService(IMessageBus bus)
        {
            _bus = bus;
        }

        public Rect? SafeArea => _zone?.CurrentState;

        private readonly IMessageBus _bus;
        private IDangerZoneBehaviour _zone;

        public void Subscribe()
        {
            _bus.RegisterHandler<DangerZoneStarted>(this);
            _bus.RegisterHandler<TilemapGenerated>(this);
            _bus.RegisterHandler<GameStartedFromClient>(this);
        }

        public void Handle(DangerZoneStarted message, IMessageSender sender)
        {
            _zone = sender as IDangerZoneBehaviour;
        }

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            _zone = null;
        }

        public void Handle(GameStartedFromClient message, IMessageSender sender)
        {
            _zone = null;
        }

        public void Dispose()
        {
            _bus.UnregisterHandler<DangerZoneStarted>(this);
            _bus.UnregisterHandler<TilemapGenerated>(this);
            _bus.UnregisterHandler<GameStartedFromClient>(this);
        }
    }
}
