using NSubstitute;
using NUnit.Framework;
using Tanks.Audio;
using Tanks.Client.Items;
using Tanks.Shared.Input;
using Tanks.Shared.Items.Active;
using Tanks.Shared.Messaging;

namespace Tanks.Client.Tests.Items
{
    public sealed class ActiveItemUserTests
    {
        private IInputProviderComponent<ItemInput> _input;
        private IActiveItemOwnerBehaviour _owner;
        private ActiveItemUser _user;

        [SetUp]
        public void SetUp()
        {
            _input = Substitute.For<IInputProviderComponent<ItemInput>>();
            IAudioPlayer audioPlayer = Substitute.For<IAudioPlayer>();
            IMessageBus bus = Substitute.For<IMessageBus>();
            _owner = Substitute.For<IActiveItemOwnerBehaviour>();

            _owner.IsOwner.Returns(true);
            _owner.SlotCount.Returns(4);

            _owner.GetBehaviour<IInputProviderComponent<ItemInput>>()
                .Returns(_input);

            _user = new ActiveItemUser(audioPlayer, bus);
        }

        [Test]
        public void Update_SelectsBeforeRequestingUse()
        {
            int index = _owner.SlotCount - 1;

            _input.Read().Returns(new ItemInput
            {
                SelectionIndex = index,
                WasUsePressed = true
            });

            _user.Initialize(_owner);
            _user.Update(0);

            Received.InOrder(() =>
            {
                _owner.SelectItem(index);
                _owner.RequestUsingSelectedAsClient();
            });
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void Update_RelativeSelectionWrapsAtBothEnds(int offset)
        {
            int last = _owner.SlotCount - 1;
            int initial = offset < 0 ? 0 : last;
            int expected = offset < 0 ? last : 0;

            _owner.SelectedItemIndex.Returns(initial);
            _input.Read().Returns(new ItemInput { SelectionIndexOffset = offset });

            _user.Initialize(_owner);
            _user.Update(0);

            _owner.Received(1).SelectItem(expected);
            _owner.DidNotReceive().RequestUsingSelectedAsClient();
        }

        [Test]
        public void Update_RemoteOwnerDoesNotConsumeLocalInput()
        {
            _owner.IsOwner.Returns(false);

            _user.Initialize(_owner);
            _user.Update(0);

            _owner.DidNotReceive()
                .GetBehaviour<IInputProviderComponent<ItemInput>>();

            _input.DidNotReceive().Read();
        }
    }
}
