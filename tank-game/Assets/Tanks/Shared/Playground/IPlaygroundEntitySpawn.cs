using Tanks.Shared.Entities;

namespace Tanks.Shared.Playground
{
    public interface IPlaygroundEntitySpawn : INetworkBehaviourExtended
    {
        SpawnableEntity Prefab { get; }
        bool CanRespawn { get; }
    }
}
