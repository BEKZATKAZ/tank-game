using Cysharp.Threading.Tasks;
using NSubstitute;
using NUnit.Framework;
using Tanks.Core.Repositories;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Behaviours.DamageBased;
using Tanks.Shared.Items.Data;
using UnityEngine;

namespace Tanks.Shared.Tests.Items
{
    public class SharedItemDatabaseTests
    {
        private IResourceLoader _loader;
        private SharedItemDatabase _service;
        private SharedItemDatabaseConfig _databaseConfig;

        [SetUp]
        public void Setup()
        {
            _loader = Substitute.For<IResourceLoader>();
            _service = new SharedItemDatabase(_loader);
            _databaseConfig = ScriptableObject.CreateInstance<SharedItemDatabaseConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_databaseConfig) Object.DestroyImmediate(_databaseConfig);
        }

        [Test]
        public void Initialize_DownloadsItems()
        {
            var tcs = new UniTaskCompletionSource<SharedItemDatabaseConfig>();

            _loader
                .LoadAsync<SharedItemDatabaseConfig>("SharedItemDatabase")
                .Returns(tcs.Task);

            _service.WaitForInitializationAsync();

            ItemConfig a = new ItemConfig();
            a.InitializeFromEditor("test-item1", ItemTier.Uncommon, new(), new());

            ItemConfig b = new ItemConfig();
            b.InitializeFromEditor("lucky-shot", ItemTier.Rare, new(), new());

            _databaseConfig.AddFromEditor(a);
            _databaseConfig.AddFromEditor(b);

            tcs.TrySetResult(_databaseConfig);

            Assert.That(_service.GetBehaviourTypes(a.Identifier), Is.Empty);

            Assert.That(_service.Get(new ItemIdentifier("test-item1")), Is.EqualTo(a));
            Assert.That(_service.Get(b.Identifier), Is.EqualTo(b));
            Assert.That(_service.GetBehaviourTypes(b.Identifier),
                Is.EqualTo(new[] { typeof(LuckyShotBehaviour) }));

            // Should not call loader twice
            _service.WaitForInitializationAsync();
            _loader.Received(1).LoadAsync<SharedItemDatabaseConfig>(Arg.Any<string>());
        }
    }
}
