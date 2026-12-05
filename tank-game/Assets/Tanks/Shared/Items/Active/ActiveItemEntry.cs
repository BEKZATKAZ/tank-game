using Tanks.Shared.Items.Data;
using Unity.Mathematics;

namespace Tanks.Shared.Items.Active
{
    public sealed class ActiveItemEntry
    {
        public IItemConfig Config { get; private set; }
        internal uint Version { get; private set; }
        public float LastUsedTime { get; private set; }

        public void Initialize(IItemConfig config)
        {
            Config = config;
            Version++;
            LastUsedTime = float.NegativeInfinity;
        }

        public float GetRemainingTimeSeconds(float now)
        {
            if (Config is null) return 0;

            float cooldown = Config.ActiveConfig.CooldownSeconds;
            float elapsed = now - LastUsedTime;

            return math.max(0, cooldown - elapsed);
        }

        public bool IsUsable()
        {
            return Config?.ActiveConfig.CooldownSeconds > 0;
        }

        public bool TryUse(float now)
        {
            if (IsUsable() == false || GetRemainingTimeSeconds(now) > 0) return false;
            RecordUse(now);
            return true;
        }

        internal void RecordUse(float now) => LastUsedTime = now;
    }
}
