using Cysharp.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Tanks.Core.Repositories;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Unity.Multiplayer;

namespace Tanks.Shared.Items
{
    public sealed class SharedItemDatabase : IItemDatabase
    {
        public SharedItemDatabase(IResourceLoader loader)
        {
            _loader = loader;
        }

        public IEnumerable<IItemConfig> Items => _items.Values;

        private readonly IResourceLoader _loader;

        private Dictionary<ItemIdentifier, IItemConfig> _items;
        private Dictionary<ItemIdentifier, Type[]> _behaviourTypes;

        public async UniTask WaitForInitializationAsync()
        {
            if (_items != null) return;

            MultiplayerRoleFlags role = MultiplayerRolesManager.ActiveMultiplayerRoleMask;
            bool isServer = role is MultiplayerRoleFlags.Server;

            SharedItemDatabaseConfig database = await _loader
                .LoadAsync<SharedItemDatabaseConfig>("SharedItemDatabase");

            Dictionary<ItemIdentifier, IItemConfig> items = database.Items
                .ToDictionary(k => k.Identifier, v => v as IItemConfig);

            _behaviourTypes = UnityEngine.Assemblies.CurrentAssemblies
                .GetLoadedAssemblies()
                .SelectMany(x => x.GetTypes())
                .Where(x => IsValidBehaviourType(x, isServer, items))
                .GroupBy(x => x.GetCustomAttribute<ItemBehaviourAttribute>()
                    .TargetIdentifier)
                .ToDictionary(
                    group => group.Key, group => group.Distinct().ToArray());

            _items = items;
        }

        public IReadOnlyList<Type> GetBehaviourTypes(in ItemIdentifier id)
        {
            return _behaviourTypes.TryGetValue(id, out Type[] result)
                ? result
                : Array.Empty<Type>();
        }

        public IItemConfig Get(in ItemIdentifier id)
        {
            return _items[id];
        }

        private static bool IsValidBehaviourType(
            Type type,
            bool isServer,
            Dictionary<ItemIdentifier, IItemConfig> items)
        {
            if (type.IsAbstract) return false;
            if (typeof(ItemBehaviourBase).IsAssignableFrom(type) == false) return false;

            ItemBehaviourAttribute attribute = type
                .GetCustomAttribute<ItemBehaviourAttribute>();

            if (attribute is null) return false;

            if (items.ContainsKey(attribute.TargetIdentifier) == false) return false;

            string assemblyName = type.Assembly.FullName;
            string expectedToken = isServer ? "server" : "client";

            StringComparison comparison = StringComparison.InvariantCultureIgnoreCase;

            return assemblyName.Contains(expectedToken, comparison) ||
                assemblyName.Contains("shared", comparison);
        }
    }
}
