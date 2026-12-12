using System;
using Unity.Behavior;
using Unity.Properties;

namespace Tanks.Server.AI.Composites
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Try branches in order this tick",
        category: "Flow",
        id: "35e930b91663943833295dc15db3d3d1")]
    public sealed partial class FrameSelectorComposite : Composite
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

            if (status == Status.Success) return status;

            if (status == Status.Running || status == Status.Waiting) return Status.Waiting;

            _index++;
            return RunChildren();
        }

        private Status RunChildren()
        {
            for (; _index < Children.Count; _index++)
            {
                Status status = StartNode(Children[_index]);

                if (status == Status.Success) return status;

                if (status == Status.Running || status == Status.Waiting) return Status.Waiting;
            }

            return Status.Failure;
        }
    }
}
