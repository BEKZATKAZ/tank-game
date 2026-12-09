using System.Linq;
using Tanks.Core;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Teams;
using Unity.Netcode;
using UnityEngine;

namespace Tanks.Server.Bootstrap
{
    public sealed class PlayerConnector : NetworkComponent<IGameStartBehaviour>
    {
        public PlayerConnector(
            IClientConnectionValidator validator,
            IConnectedClientService clientService,
            ISessionSettingsService sessionSettings,
            ITeamBehaviourService teamService,
            ServerLobbyTeams lobbyTeams)
        {
            _validator = validator;
            _clientService = clientService;
            _sessionSettings = sessionSettings;
            _teamService = teamService;
            _lobbyTeams = lobbyTeams;
        }

        private readonly IClientConnectionValidator _validator;
        private readonly IConnectedClientService _clientService;
        private readonly ISessionSettingsService _sessionSettings;
        private readonly ITeamBehaviourService _teamService;
        private readonly ServerLobbyTeams _lobbyTeams;
        private bool _allPlayersConnected;

        protected override void OnInitialize()
        {
            if (NetworkManager.Singleton == false) return;

            NetworkManager.Singleton.ConnectionApprovalCallback += ApprovalCheck;
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;

            NetworkManager.Singleton
                .OnClientDisconnectCallback += OnClientDisconnected;
        }

        protected override void OnDestroy()
        {
            if (NetworkManager.Singleton == false) return;

            NetworkManager.Singleton.ConnectionApprovalCallback -= ApprovalCheck;
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;

            NetworkManager.Singleton
                .OnClientDisconnectCallback -= OnClientDisconnected;
        }

        public void ApprovalCheck(
            NetworkManager.ConnectionApprovalRequest request,
            NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;

            if (_allPlayersConnected)
            {
                response.Reason = "session-already-started";
                response.Approved = false;
                return;
            }

            ResultType<ClientConnectionPayload> result = _validator.Validate(
                request.Payload);

            if (result.IsSuccess)
            {
                if (_clientService.GetConnectedClientIds().Any(id =>
                    _clientService.GetClientData(
                        id).PlayerId == result.Value.PlayerId))
                {
                    response.Reason = "duplicate-player-id";
                    response.Approved = false;
                    return;
                }

                bool directSceneTest = false;
#if UNITY_EDITOR
                directSceneTest = result.Value.IsDirectSceneTest;
#endif

                if (_lobbyTeams.TryGetTeam(result.Value.PlayerId, out int team) == false)
                {
                    response.Reason = "invalid-player-id";
                    response.Approved = false;
                    return;
                }

                ClientData data = new ClientData(
                    result.Value.DisplayName,
                    result.Value.Equipped,
                    result.Value.PlayerId,
                    teamIndex: team,
                    directSceneTest);

                _clientService.AddClient(request.ClientNetworkId, data);

                response.Approved = true;
                return;
            }

            Debug.LogWarningFormat("Client rejected, reason: '{0}'",
                result.ErrorCode);

            response.Reason = result.ErrorCode;
            response.Approved = false;
        }

        public void OnClientConnected(ulong clientId)
        {
            // Discard host (server)
            if (clientId == 0) return;

            int currentCount = _clientService.ConnectedClientCount;

            if (currentCount < _sessionSettings.GetSettings(
                ).DesiredPlayerCount) return;

            _allPlayersConnected = true;
            Behaviour.PrepareGame();
        }

        public void OnClientDisconnected(ulong clientId)
        {
            // Shutdown if the host leaves
            if (clientId == 0)
            {
                Debug.Log("Host left, shutting down");
                Application.Quit(0);
                return;
            }

            _clientService.RemoveClient(clientId);

            if (_teamService.TryGetTeamByPlayerId(clientId, out Team team))
            {
                _teamService.RemovePlayerEveryoneRpc(team.Id, clientId);
            }

            if (_clientService.ConnectedClientCount > 0) return;
            Application.Quit(0);
        }
    }
}
