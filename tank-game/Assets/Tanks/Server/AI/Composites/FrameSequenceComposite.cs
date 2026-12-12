using System;
using Unity.Behavior;
using Unity.Properties;

namespace Tanks.Server.AI.Composites
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Run children in order this tick",
        category: "Flow",
        id: "c6cf7db19ced03dc401941d824f9eb81")]
    public sealed partial class FrameSequenceComposite : Composite
    {
        private int _index;

        protected override Status OnStart()
        {
            _index = 0;
            return RunChildren();
        }

        protected override Status OnUpdate()
        {
            Status status = Children[_index].CurrentStatus;

            if (status == Status.Failure) return status;

            if (status == Status.Running || status == Status.Waiting) return Status.Waiting;

            _index++;
            return RunChildren();
        }

        private Status RunChildren()
        {
            for (; _index < Children.Count; _index++)
            {
                Status status = StartNode(Children[_index]);

                if (status == Status.Failure) return status;

                if (status == Status.Running || status == Status.Waiting) return Status.Waiting;
            }

            return Status.Success;
        }
    }
}
