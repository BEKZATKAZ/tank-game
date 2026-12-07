using System.Collections.Generic;
using System.Linq;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Teams;
using Unity.Mathematics;

namespace Tanks.Server.GameModes
{
    public sealed class TeamsMode : ServerGameModeBase
    {
        public TeamsMode(
            IConnectedClientService clientService, IServerGameModeService gameModes)
            : base(clientService, gameModes)
        {
        }

        protected override GameModeType TargetGameMode => GameModeType.Teams;

        protected override void CreateTeams()
        {
            ushort nextTeamId = 1;

            foreach (IGrouping<int, (ulong, ClientData)> teamPlayers in ClientService
                .GetConnectedClientIds()
                .Select(id => (Id: id, Data: ClientService.GetClientData(id)))
                .GroupBy(player => player.Data.TeamIndex)
                .OrderBy(team => team.Key))
            {
                TeamId id = new TeamId(nextTeamId++);

                TeamService.CreateTeamEveryoneRpc(id);
                Team team = TeamService.GetTeam(id);

                foreach ((ulong clientId, ClientData data) in teamPlayers)
                {
                    AddPlayerToTeam(team, clientId, data);
                }
            }
        }

        protected override void SpawnRoundPlayers(
            IGameStartBehaviour bootstrap, PlayerSpawnPositions positions)
        {
            ulong[][] teams = TeamService
                .GetAllTeams()
                .Where(team => team.Players.Any())
                .OrderBy(team => team.Id.Value)
                .Select(team => team.Players.Select(player => player.PlayerId)
                    .ToArray())
                .ToArray();

            List<float2> anchors = new List<float2>(teams.Length);
            int largestTeamSize = 0;

            foreach (ulong[] team in teams)
            {
                if (positions.TryTakeFarthest(anchors, out float2 anchor) == false)
                {
                    return;
                }

                anchors.Add(anchor);
                largestTeamSize = math.max(largestTeamSize, team.Length);
                bootstrap.SpawnPlayer(team[0], anchor);
            }

            for (int member = 1; member < largestTeamSize; member++)
            {
                for (int team = 0; team < teams.Length; team++)
                {
                    if (member >= teams[team].Length) continue;

                    float2 anchor = anchors[team];

                    if (positions.TryTakeNearest(
                        anchor, out float2 position) == false)
                    {
                        return;
                    }

                    bootstrap.SpawnPlayer(teams[team][member], position);
                }
            }
        }
    }
}
