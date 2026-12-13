using NaughtyAttributes;
using Tanks.Shared.Entities;
using Tanks.Shared.Teams;
using Unity.Netcode;
using UnityEngine;
using VContainer;

namespace Tanks.Client.Entities
{
    [RequireComponent(typeof(SpawnableEntity))]
    public class TeamDeployedEntityVisuals : MonoBehaviour
    {
        [Header("Sprites")]
        [SerializeField, Required] private SpriteRenderer _renderer;
        [SerializeField, Required] private Sprite _friendly;
        [SerializeField, Required] private Sprite _hostile;

        [Header("Colors")]
        [SerializeField] private Color _friendlyColor = Color.white;
        [SerializeField] private Color _hostileColor = Color.white;

        private ITeamBehaviourService _teamService;
        private SpawnableEntity _entity;

        [Inject]
        public void Construct(ITeamBehaviourService teamService)
        {
            _teamService = teamService;
        }

        private void Awake()
        {
            _renderer.sprite = null;
            _entity = GetComponent<SpawnableEntity>();
        }

        private void LateUpdate()
        {
            if (_renderer.sprite) return;
            if (_entity.SpawnedBy is not { IsValid: true }) return;
            if (_teamService is null || NetworkManager.Singleton == null) return;

            Team ownerTeam = _entity.SpawnedBy
                .GetBehaviour<ITeamParticipantBehaviour>()?.BelongsTo;

            bool friendly = _entity.SpawnedBy.IsOwner ||
                (ownerTeam != null && _teamService.TryGetTeamByPlayerId(
                    NetworkManager.Singleton.LocalClientId, out Team localTeam) &&
                    localTeam.Id == ownerTeam.Id);

            _renderer.sprite = friendly ? _friendly : _hostile;
            _renderer.color = friendly ? _friendlyColor : _hostileColor;
        }
    }
}
