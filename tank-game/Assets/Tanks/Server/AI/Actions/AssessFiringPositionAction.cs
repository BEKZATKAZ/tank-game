using System;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;
using Action = Unity.Behavior.Action;

namespace Tanks.Server.AI.Actions
{
    [Serializable, GeneratePropertyBag]
    [NodeDescription(
        name: "Assess Firing Position",
        story: "Assess a firing position for [AimTarget]",
        category: "Action/Bot",
        id: "3d10df79d2bd2fed88af5f0010d31a98")]
    public sealed partial class AssessFiringPositionAction : Action
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Navigation;
        [SerializeReference] public BlackboardVariable<WeaponHolderBehaviour> WeaponHolder;
        [SerializeReference] public BlackboardVariable<Transform> AimTarget;
        [SerializeReference] public BlackboardVariable<bool> NeedsRetreat;
        [SerializeReference] public BlackboardVariable<bool> ShouldHold;

        protected override Status OnStart()
        {
            bool retreat = false;
            bool inRange = Navigation.Value.Combat.TryGetFiringPosition(
                WeaponHolder.Value, AimTarget.Value, out retreat);

            NeedsRetreat.Value = inRange && retreat;
            ShouldHold.Value = inRange && retreat == false &&
                AimTarget.Value.TryGetComponent(out ITeamParticipantBehaviour _) == false;

            return Status.Success;
        }
    }
}
