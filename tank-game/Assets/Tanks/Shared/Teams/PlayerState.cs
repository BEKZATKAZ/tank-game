using System;
using Tanks.Core.Players;

namespace Tanks.Shared.Teams
{
    public enum PlayerPointType
    {
        Eliminations,
        Assistance,
        Deaths
    };

    public class PlayerState
    {
        public PlayerState(ulong playerId, string displayName, TeamId teamId, EquippedCosmetics equipped = default)
        {
            PlayerId = playerId;
            DisplayName = displayName;
            BelongsTo = teamId;
            Equipped = equipped;
        }

        public event Action<PlayerState> Updated;

        public EquippedCosmetics Equipped { get; }
        public ulong PlayerId { get; }
        public string DisplayName { get; }
        public TeamId BelongsTo { get; }

        public bool IsEliminated { get; private set; }
        public bool IsLocalPlayer { get; private set; }

        public int Eliminations { get; private set; }
        public int Assistance { get; private set; }
        public int Deaths { get; private set; }
        public ulong PingMilliseconds { get; private set; }

        public void SetPing(ulong milliseconds)
        {
            if (PingMilliseconds == milliseconds) return;

            PingMilliseconds = milliseconds;
            Updated?.Invoke(this);
        }

        public PlayerState SetEliminated(bool value)
        {
            if (IsEliminated == value) return this;

            IsEliminated = value;
            Updated?.Invoke(this);
            return this;
        }

        public PlayerState SetLocalPlayer(bool value)
        {
            if (IsLocalPlayer == value) return this;

            IsLocalPlayer = value;
            Updated?.Invoke(this);
            return this;
        }

        public int GetPoints(PlayerPointType type) => type switch
        {
            PlayerPointType.Eliminations => Eliminations,
            PlayerPointType.Assistance => Assistance,
            PlayerPointType.Deaths => Deaths,
            _ => throw new NotImplementedException()
        };

        public void AddPoints(PlayerPointType type, int amount)
        {
            _ = type switch
            {
                PlayerPointType.Eliminations => Eliminations += amount,
                PlayerPointType.Assistance => Assistance += amount,
                PlayerPointType.Deaths => Deaths += amount,
                _ => throw new NotImplementedException()
            };

            Updated?.Invoke(this);
        }

        public void OverridePoints(int eliminations, int assistance, int deaths)
        {
            Eliminations = eliminations;
            Assistance = assistance;
            Deaths = deaths;
            Updated?.Invoke(this);
        }
    }
}
