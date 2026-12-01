using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using Tanks.Shared.Items.Data;

namespace Tanks.Shared.Items
{
    public interface IItemDatabase
    {
        IEnumerable<IItemConfig> Items { get; }

        UniTask WaitForInitializationAsync();
        IItemConfig Get(in ItemIdentifier id);
        IReadOnlyList<Type> GetBehaviourTypes(in ItemIdentifier id);
    }
}
