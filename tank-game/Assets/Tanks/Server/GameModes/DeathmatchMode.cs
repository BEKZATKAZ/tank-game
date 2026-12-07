using System.Collections.Generic;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Teams;
using Unity.Mathematics;

namespace Tanks.Server.GameModes
{
    public sealed class DeathmatchMode : ServerGameModeBase
    {
        public DeathmatchMode(
            IConnectedClientService clientService, IServerGameModeService gameModes)
            : base(clientService, gameModes)
        {
        }

        protected override GameModeType TargetGameMode => GameModeType.Deathmatch;

        protected override void CreateTeams()
        {
            foreach (ulong clientId in ClientService.GetConnectedClientIds())
            {
                ClientData data = ClientService.GetClientData(clientId);
                TeamId id = new TeamId((ushort)(clientId + 100));

                TeamService.CreateTeamEveryoneRpc(id);
                AddPlayerToTeam(TeamService.GetTeam(id), clientId, data);
            }
        }

        protected override void SpawnRoundPlayers(
            IGameStartBehaviour bootstrap, PlayerSpawnPositions positions)
        {
            List<float2> used = new List<float2>(ClientService.ConnectedClientCount);

            foreach (ulong clientId in ClientService.GetConnectedClientIds())
            {
                if (positions.TryTakeFarthest(used, out float2 position) == false)
                {
                    break;
                }

                used.Add(position);
                bootstrap.SpawnPlayer(clientId, position);
            }
        }
    }
}
