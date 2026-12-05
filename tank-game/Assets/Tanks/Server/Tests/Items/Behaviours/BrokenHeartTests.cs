using NSubstitute;
using NUnit.Framework;
using Tanks.Server.Entities;
using Tanks.Server.Items.Behaviours.Active;
using Tanks.Shared.Effects;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Items.Data;
using Tanks.Shared.Teams;
using Tanks.Shared.Tests.Items;
using Tanks.Utils;

namespace Tanks.Server.Tests.Items.Behaviours
{
    public sealed class BrokenHeartTests : ItemBehaviourTestBase<BrokenHeartBehaviour>
    {
        private IAuthoritativeHealth _health;
        private IHealthBehaviour _healthBehaviour;

        protected override void InitializeConfig()
        {
            AddItemStat("amount", new ItemStat { Value = 40, Type = ItemStatType.Percent });
        }

        public override void Setup()
        {
            base.Setup();

            _health = Substitute.For<IAuthoritativeHealth>();
            _healthBehaviour = Substitute.For<IHealthBehaviour>();

            MockOwner.GetBehaviour<IHealthBehaviour>().Returns(_healthBehaviour);
            _healthBehaviour.Require<IAuthoritativeHealth>().Returns(_health);
        }

        [TestCase(25, 100u)]
        [TestCase(98, 100u)]
        public void Damage_HealsFromEnemyHitsUpToMaxHealth(int current, uint max)
        {
            Team ownerTeam = new Team(new TeamId(1));
            Team enemyTeam = new Team(new TeamId(2));
            IEntityBehaviour target = MakeTarget(enemyTeam);
            float damage = 20;

            SetOwnerTeam(ownerTeam);
            _health.GetState().Returns(new HealthState(current, max));

            Behaviour.OnDealDamage(target, ref damage);

            int gain = (int)(damage * Config.GetStat("amount").Value / 100);
            _health.Received(1).SetState(new HealthState(current + gain, max));
            Assert.That(damage, Is.EqualTo(20));
        }

        [Test]
        public void Damage_IgnoresSelfAlliesPropsAndDeadEnemies()
        {
            Team team = new Team(new TeamId(1));
            IEntityBehaviour ally = MakeTarget(team);
            IEntityBehaviour prop = MakeTarget(null);
            IEntityBehaviour dead = MakeTarget(new Team(new TeamId(2)), 0);
            float damage = 20;

            SetOwnerTeam(team);
            _health.GetState().Returns(new HealthState(20, 100));

            Behaviour.OnDealDamage(MockOwner.Entity, ref damage);
            Behaviour.OnDealDamage(ally, ref damage);
            Behaviour.OnDealDamage(prop, ref damage);
            Behaviour.OnDealDamage(dead, ref damage);

            _health.DidNotReceiveWithAnyArgs().SetState(default);
        }

        [TestCase(10, 5)]
        [TestCase(9, 5)]
        public void Removal_HalvesCurrentHealthAndPreservesMax(int current, int remaining)
        {
            HealthState state = new HealthState(current, 120);

            _health.GetState().Returns(state);

            Behaviour.OnRemoved();

            _health.Received(1).SetState(new HealthState(remaining, state.Max));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Removal_LeavesDeadOrOneHealthOwnerUnchanged(int current)
        {
            _health.GetState().Returns(new HealthState(current, 100));

            Behaviour.OnRemoved();

            _health.DidNotReceiveWithAnyArgs().SetState(default);
        }

        [Test]
        public void Healing_RemainsBlockedUntilFinalCopyIsRemoved()
        {
            BrokenHeartHealingBehaviour healing = new BrokenHeartHealingBehaviour();
            IEffectOwnerBehaviour effects = Substitute.For<IEffectOwnerBehaviour>();

            MockOwner.GetBehaviour<IEffectOwnerBehaviour>().Returns(effects);
            healing.Initialize(MockOwner, Config);
            healing.OnPickup();

            Assert.That(_healthBehaviour.CanHeal, Is.False);
            effects.Received(1).SetImmune(EffectType.Healing, true);

            MockOwner.GetInstanceCountOf(Config.Identifier).Returns(1);
            healing.OnRemoved();

            Assert.That(_healthBehaviour.CanHeal, Is.False);
            effects.DidNotReceive().SetImmune(EffectType.Healing, false);

            MockOwner.GetInstanceCountOf(Config.Identifier).Returns(0);
            healing.OnRemoved();

            Assert.That(_healthBehaviour.CanHeal, Is.True);
            effects.Received(1).SetImmune(EffectType.Healing, false);
        }

        private void SetOwnerTeam(Team team)
        {
            ITeamParticipantBehaviour participant =
                Substitute.For<ITeamParticipantBehaviour>();

            participant.BelongsTo.Returns(team);
            MockOwner.GetBehaviour<ITeamParticipantBehaviour>().Returns(participant);
        }

        private static IEntityBehaviour MakeTarget(Team team, int current = 100)
        {
            IEntityBehaviour target = Substitute.For<IEntityBehaviour>();
            IHealthBehaviour health = Substitute.For<IHealthBehaviour>();
            ITeamParticipantBehaviour participant =
                Substitute.For<ITeamParticipantBehaviour>();

            participant.BelongsTo.Returns(team);
            health.ServerState.Returns(
                new BindableProperty<HealthState>(new HealthState(current, 100)));

            target.GetBehaviour<ITeamParticipantBehaviour>().Returns(participant);
            target.GetBehaviour<IHealthBehaviour>().Returns(health);

            return target;
        }
    }
}
