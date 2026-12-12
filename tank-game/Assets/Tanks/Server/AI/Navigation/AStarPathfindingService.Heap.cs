namespace Tanks.Server.AI.Navigation
{
    public sealed partial class AStarPathfindingService
    {
        private int[] _heap;
        private int[] _heapIndices;
        private int _openCount;

        private void Push(int node)
        {
            SiftUp(node, _openCount++);
        }

        private void SiftUp(int node, int index)
        {
            while (index > 0)
            {
                int parentIndex = (index - 1) / 2;
                int parent = _heap[parentIndex];

                if (Precedes(node, parent) == false) break;

                SetHeapNode(index, parent);
                index = parentIndex;
            }

            SetHeapNode(index, node);
        }

        private int Pop()
        {
            int root = _heap[0];
            int last = _heap[--_openCount];

            _heapIndices[root] = CLOSED;

            if (_openCount == 0) return root;

            int index = 0;

            while (index < _openCount / 2)
            {
                int childIndex = index * 2 + 1;
                int rightIndex = childIndex + 1;

                if (rightIndex < _openCount &&
                    Precedes(_heap[rightIndex], _heap[childIndex]))
                {
                    childIndex = rightIndex;
                }

                int child = _heap[childIndex];

                if (Precedes(child, last) == false) break;

                SetHeapNode(index, child);
                index = childIndex;
            }

            SetHeapNode(index, last);
            return root;
        }

        private void SetHeapNode(int index, int node)
        {
            _heap[index] = node;
            _heapIndices[node] = index;
        }

        private bool Precedes(int left, int right)
        {
            int leftPriority = _priorities[left];
            int rightPriority = _priorities[right];

            return leftPriority < rightPriority ||
                (leftPriority == rightPriority && _costs[left] > _costs[right]);
        }
    }
}
