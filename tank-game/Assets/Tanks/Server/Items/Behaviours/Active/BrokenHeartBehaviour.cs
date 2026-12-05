using Tanks.Server.Entities;
using Tanks.Shared.Entities;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.Items.Behaviours;
using Tanks.Shared.Teams;
using Unity.Mathematics;

namespace Tanks.Server.Items.Behaviours.Active
{
    [ItemBehaviour("broken-heart")]
    public sealed class BrokenHeartBehaviour : ActiveItemBehaviourBase
    {
        public override void OnActiveUse() { }

        public override void OnDealDamage(IEntityBehaviour target, ref float damage)
        {
            if (damage <= 0 || target == Owner.Entity) return;

            Team ownerTeam = Owner.GetBehaviour<ITeamParticipantBehaviour>()?.BelongsTo;
            Team targetTeam = target.GetBehaviour<ITeamParticipantBehaviour>()?.BelongsTo;

            if (ownerTeam is null || targetTeam is null || ownerTeam.Id == targetTeam.Id)
            {
                return;
            }

            IHealthBehaviour targetHealth = target.GetBehaviour<IHealthBehaviour>();

            if (targetHealth?.ServerState.Value.Current is not > 0) return;

            IAuthoritativeHealth health = GetHealth();
            HealthState state = health.GetState();

            if (state.Current <= 0 || state.Current >= state.Max) return;

            float gain = math.floor((float)damage * Config.GetStat("amount").Value * 0.01f);
            int missing = (int)state.Max - state.Current;
            int restored = (int)math.clamp(gain, 0, missing);

            if (restored > 0)
            {
                health.SetState(new HealthState(state.Current + restored, state.Max));
            }
        }

        public override void OnDestroy()
        {
            IAuthoritativeHealth health = GetHealth();
            HealthState state = health.GetState();

            if (state.Current <= 1) return;
            int remaining = state.Current - state.Current / 2;

            health.SetState(new HealthState(remaining, state.Max));
        }

        private IAuthoritativeHealth GetHealth()
        {
            return Owner.GetBehaviour<IHealthBehaviour>().Require<IAuthoritativeHealth>();
        }
    }
}
