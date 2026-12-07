using Cysharp.Threading.Tasks;
using System;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Tanks.Core.Lobbies.Sessions;
using Tanks.Shared.Bootstrap;
using Tanks.Shared.Entities.Health;
using Tanks.Shared.GameModes;
using Tanks.Shared.Teams;

namespace Tanks.Server.GameModes
{
    public abstract class ServerGameModeBase : GameModeComponentBase
    {
        protected ServerGameModeBase(
            IConnectedClientService clientService,
            IServerGameModeService gameModes)
        {
            ClientService = clientService;
            _gameModes = gameModes;
        }

        protected IConnectedClientService ClientService { get; }

        private readonly IServerGameModeService _gameModes;
        private bool _hasCreatedTeams;
        private uint _endCalledCount;

        public void DespawnPlayers(IGameStartBehaviour bootstrap)
        {
            bootstrap.DespawnAllPlayers();
        }

        public void SpawnPlayers(
            IGameStartBehaviour bootstrap, MapGenerationSettings map)
        {
            if (_hasCreatedTeams == false)
            {
                CreateTeams();
                _hasCreatedTeams = true;
            }

            Span<byte> seedBuffer = stackalloc byte[sizeof(uint)];
            RandomNumberGenerator.Fill(seedBuffer);

            uint seed = MemoryMarshal.Read<uint>(seedBuffer);
            using PlayerSpawnPositions positions =
                new PlayerSpawnPositions(map, seed);

            SpawnRoundPlayers(bootstrap, positions);
        }

        protected abstract void CreateTeams();

        protected abstract void SpawnRoundPlayers(
            IGameStartBehaviour bootstrap, PlayerSpawnPositions positions);

        protected void AddPlayerToTeam(Team team, ulong clientId, ClientData data)
        {
            team.AddPlayer(clientId, data.DisplayName, data.Equipped);
            TeamService.AddPlayerClientRpc(new AddPlayerPayload
            {
                BelongsTo = team.Id,
                OwnerPlayerId = clientId,
                DisplayName = data.DisplayName,
                Body = data.Equipped.Body ?? "v3-body",
                Turret = data.Equipped.Turret ?? "v3-turret"
            });
        }

        protected override void OnInitialize()
        {
            if (IsTargetMode) _gameModes.Register(this);
            base.OnInitialize();
        }

        protected override void OnDestroy()
        {
            _gameModes.Unregister(this);
            base.OnDestroy();
        }

        protected override async void OnPlayerEliminated(Died message)
        {
            if (GetAliveTeamCount() > 1) return;
            EndRound();

            uint lastCount = ++_endCalledCount;
            await UniTask.Delay(TimeSpan.FromSeconds(1.5f));

            if (lastCount != _endCalledCount) return;

            Team winningTeam = TeamService
                .GetAllTeams()
                .FirstOrDefault(team => team.Players.Any(
                    player => player.IsEliminated == false));

            if (winningTeam != null)
            {
                TeamService.AddTeamScoreEveryoneRpc(winningTeam.Id, amount: 1);
            }

            MoveToNextRoundOrEnd();
        }
    }
}
