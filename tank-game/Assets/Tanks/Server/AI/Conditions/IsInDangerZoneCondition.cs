using System;
using Unity.Behavior;
using Unity.Properties;
using UnityEngine;

namespace Tanks.Server.AI.Conditions
{
    [Serializable, GeneratePropertyBag]
    [Condition(
        name: "Is In Danger Zone",
        story: "Bot is in the danger zone",
        category: "Conditions",
        id: "4ae296005d5541fea36127183429f99b")]
    public sealed partial class IsInDangerZoneCondition : Condition
    {
        [SerializeReference] public BlackboardVariable<AgentNavigationComponent> Agent;

        public override bool IsTrue()
        {
            AgentNavigationComponent mover = Agent?.Value;
            return mover && mover.Travel is not null &&
                mover.Travel.AllowsPosition(mover.Position) == false;
        }
    }
}
