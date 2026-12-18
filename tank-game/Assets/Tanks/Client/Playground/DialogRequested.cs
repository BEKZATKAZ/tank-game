using Tanks.Shared.Playground.Dialogs;

namespace Tanks.Client.Playground.Dialogs
{
    public struct DialogRequested
    {
        public string Key;
        public DialogSequenceBehaviour Behaviour;
    }

    public struct DialogSequenceStarted
    {
        public DialogSequenceBehaviour Behaviour;
    }

    public struct DialogSequenceEnded
    {
        public DialogSequenceBehaviour Behaviour;
    }
}
