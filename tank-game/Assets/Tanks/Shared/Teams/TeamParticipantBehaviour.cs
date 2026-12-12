using Tanks.Shared.Entities;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.Teams
{
    [RequireComponent(typeof(EntityBehaviour))]
    public sealed class TeamParticipantBehaviour :
        NetworkBehaviourExtended, ITeamParticipantBehaviour
    {
        [Inject] private readonly ITeamBehaviourService _service;

        public Team BelongsTo
        {
            get
            {
                if (_team != null) return _team;
                _service?.TryGetTeamByPlayerId(TeammateId, out _team);
                return _team;
            }
        }

        public PlayerState State
        {
            get
            {
                if (_state is null)
                {
                    BelongsTo?.TryGetPlayer(TeammateId, out _state);
                }

                return _state;
            }
        }

        public IEntityBehaviour Entity { get; private set; }
        public ulong TeammateId { get; private set; }

        private Team _team;
        private PlayerState _state;

        private void TryFindId()
        {
            if (OwnerClientId == 0)
            {
                if (Entity.Id == default) return;
                TeammateId = ((ulong)Entity.Id.GetHashCode() + 10000UL) * 10000UL;
            }
            else TeammateId = OwnerClientId;
        }

        protected override void Update()
        {
            if (TeammateId == 0) TryFindId();
            base.Update();
        }

        protected override void OnInitialize()
        {
            Entity = GetComponent<EntityBehaviour>();
            base.OnInitialize();

            TryFindId();
            State?.SetEliminated(false);
        }

        public override void OnNetworkDespawn()
        {
            base.OnNetworkDespawn();
            State?.SetEliminated(true);
        }
    }
}
