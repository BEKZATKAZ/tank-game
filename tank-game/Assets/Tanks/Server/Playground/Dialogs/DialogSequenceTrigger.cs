using Tanks.Shared.Messaging;
using Tanks.Shared.Playground;
using Tanks.Shared.Playground.Triggers;
using VContainer;

namespace Tanks.Server.Playground.Dialogs
{
    public sealed class DialogSequenceTrigger :
        PlaygroundTrigger, IMessageHandler<GuideAttackStarted>
    {
        private IMessageBus _bus;

        [Inject]
        public void Construct(IMessageBus bus)
        {
            _bus?.UnregisterHandler<GuideAttackStarted>(this);
            _bus = bus;
            _bus.RegisterHandler<GuideAttackStarted>(this);
        }

        public void Handle(GuideAttackStarted message, IMessageSender sender)
        {
            enabled = false;
        }

        private void OnDestroy()
        {
            _bus?.UnregisterHandler<GuideAttackStarted>(this);
        }
    }
}
