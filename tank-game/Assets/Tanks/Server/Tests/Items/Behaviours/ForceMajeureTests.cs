using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Stats;
using Tanks.Shared.Tests.Items;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class ForceMajeureTests :
        ItemBehaviourTestBase<ForceMajeureBehaviour>
    {
        protected override void InitializeConfig()
        {
            AddItemStat("defense",
                new ItemStat { Value = 3, Type = ItemStatType.Flat });
            AddItemStat("damage",
                new ItemStat { Value = 35, Type = ItemStatType.Percent });
            AddItemStat("duration",
                new ItemStat { Value = 7, Type = ItemStatType.Seconds });
        }

        [Test]
        public void Use_AppliesConfiguredDefenseAndDamageForTheSameDuration()
        {
            IStatOwnerBehaviour stats = Substitute.For<IStatOwnerBehaviour>();
            float defense = Config.GetStat("defense").Value;
            float damage = Config.GetStat("damage").Value;
            float duration = Config.GetStat("duration").Value;

            MockOwner.GetBehaviour<IStatOwnerBehaviour>().Returns(stats);

            Behaviour.OnActiveUse();

            stats.Received(1).AddStat(StatType.Defense, StatValueType.Flat, defense,
                duration);

            stats.Received(1).AddStat(StatType.Damage, StatValueType.Percent, damage,
                duration);
        }
    }
}
