using System;
using Unity.Collections;
using UnityEngine;
using UnityEngine.UIElements;

namespace Tanks.UI.Gameplay.Minimap
{
    public sealed class MinimapMesh : IDisposable
    {
        private NativeArray<Vertex> _vertices;
        private NativeArray<ushort> _indices;
        private int _vertexCount;
        private int _indexCount;
        private int _vertexStart;
        private int _indexStart;

        public int VertexCount => _vertexCount - _vertexStart;

        public void Begin(int vertexCount, int indexCount)
        {
            Grow(ref _vertices, vertexCount);
            Grow(ref _indices, indexCount);
            _vertexCount = _vertexStart = 0;
            _indexCount = _indexStart = 0;
        }

        public void WriteVertex(float x, float y, Color32 tint)
        {
            _vertices[_vertexCount++] = new Vertex
            {
                position = new Vector3(x, y, Vertex.nearZ),
                tint = tint
            };
        }

        public void WriteIndex(int index) => _indices[_indexCount++] = (ushort)index;

        public void Draw(MeshGenerationContext context)
        {
            if (_indexCount == _indexStart) return;

            NativeSlice<Vertex> vertices =
                _vertices.Slice(_vertexStart, _vertexCount - _vertexStart);

            NativeSlice<ushort> indices =
                _indices.Slice(_indexStart, _indexCount - _indexStart);

            context.DrawMesh(vertices, indices, null);
            _vertexStart = _vertexCount;
            _indexStart = _indexCount;
        }

        public void Dispose()
        {
            if (_vertices.IsCreated) _vertices.Dispose();
            if (_indices.IsCreated) _indices.Dispose();
        }

        private static void Grow<T>(ref NativeArray<T> array, int required)
            where T : struct
        {
            if (required <= array.Length) return;

            int capacity = Mathf.NextPowerOfTwo(required);

            if (array.IsCreated) array.Dispose();

            array = new NativeArray<T>(
                capacity, Allocator.Persistent, NativeArrayOptions.UninitializedMemory);
        }
    }
}
