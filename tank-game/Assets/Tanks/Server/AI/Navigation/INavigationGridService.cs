using System;
using System.Runtime.InteropServices;
using Tanks.Shared.Generation;
using Tanks.Shared.Messaging;
using Unity.Collections;
using Unity.Mathematics;
using UnityEngine;

namespace Tanks.Server.AI.Navigation
{
    public enum NodeAvailability : byte
    {
        Free,
        Blocking
    }

    [StructLayout(LayoutKind.Sequential, Size = 1, Pack = 1)]
    public readonly struct BakedNode
    {
        public BakedNode(NodeAvailability availability)
        {
            Availability = availability;
        }

        public readonly NodeAvailability Availability;
    }

    public interface INavigationGridService
    {
        int2 GridResolution { get; }
        float2 GridOrigin { get; }
        BakedNode GetNodeAt(int2 position);
    }

    public sealed class NavigationGridService :
        INavigationGridService,
        IMessageHandler<TilemapGenerated>,
        IDisposable
    {
        public NavigationGridService(IMessageBus bus)
        {
            _bus = bus;
            _bus.RegisterHandler<TilemapGenerated>(this);
        }

        public const int NODE_SIZE = 2;

        public int2 GridResolution { get; private set; }
        public float2 GridOrigin { get; private set; }

        private readonly IMessageBus _bus;
        private NativeArray<BakedNode> _nodes;

        public void Dispose()
        {
            if (_nodes.IsCreated) _nodes.Dispose();

            GridResolution = default;
            _bus.UnregisterHandler<TilemapGenerated>(this);
        }

        public BakedNode GetNodeAt(int2 position)
        {
            int index = position.y * GridResolution.x + position.x;
            return _nodes[index];
        }

        public void Handle(TilemapGenerated message, IMessageSender sender)
        {
            Vector3 min = message.Bounds.min;
            Vector3 boundsSize = message.Bounds.size;
            float2 size = new float2(boundsSize.x, boundsSize.y);

            GridOrigin = new float2(min.x, min.y);
            GridResolution = (int2)(size / NODE_SIZE);

            int length = GridResolution.x * GridResolution.y;

            if (_nodes.IsCreated) _nodes.Dispose();

            if (length == 0) return;

            _nodes = new NativeArray<BakedNode>(
                length,
                Allocator.Persistent,
                NativeArrayOptions.UninitializedMemory);

            Vector2 probeSize = new Vector2(NODE_SIZE, NODE_SIZE) * 0.99f;

            for (int y = 0; y < GridResolution.y; y++)
            {
                for (int x = 0; x < GridResolution.x; x++)
                {
                    float2 cell = new float2(x, y);
                    float2 center = GridOrigin + (cell + 0.5f) * NODE_SIZE;
                    int index = y * GridResolution.x + x;

                    // Default layer only
                    if (Physics2D.OverlapBox(center, probeSize, 0, layerMask: 1))
                    {
                        _nodes[index] = new BakedNode(NodeAvailability.Blocking);
                        continue;
                    }

                    _nodes[index] = new BakedNode(NodeAvailability.Free);
                }
            }
        }
    }
}
