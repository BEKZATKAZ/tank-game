using System;
using Tanks.Server.Generation;
using Tanks.Server.Generation.Crates;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;

namespace Tanks.Server.Tests.Bootstrap
{
    internal sealed class TestCrateSpawner : ICrateSpawner
    {
        public TestCrateSpawner(Action onClear, Action onSpawn)
        {
            _onClear = onClear;
            _onSpawn = onSpawn;
        }

        private readonly Action _onClear;
        private readonly Action _onSpawn;

        public ICrateBehaviour Spawn(GeneratedCrate crate) => null;
        public void Spawn(ReadOnlySpan<GeneratedTile> tiles, uint seed)
        {
            _onSpawn();
        }

        public void Return(ICrateBehaviour instance) { }
        public void Clear() => _onClear();
    }
}
