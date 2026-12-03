using Tanks.Shared.Entities;

namespace Tanks.Shared.Effects
{
    public readonly struct EffectEntry
    {
        public EffectEntry(int startTick, float duration, IEntityBehaviour from)
            : this(default, startTick, duration, from, 0)
        {
        }

        public EffectEntry(
            EffectType type, int startTick, float duration, IEntityBehaviour from, ulong order = 0)
        {
            Type = type;
            StartTick = startTick;
            Duration = duration;
            From = from;
            Order = order;
        }

        public readonly EffectType Type;
        public readonly IEntityBehaviour From;
        public readonly int StartTick;
        public readonly float Duration;
        public readonly ulong Order;
    }
}
