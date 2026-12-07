using Tanks.Shared.Bootstrap;
using Tanks.Shared.Teams;
using Tanks.Shared.Weapons.Projectiles;
using UnityEngine;
using VContainer;

namespace Tanks.Shared.GameModes
{
    public sealed class GameModeBehaviourService :
        NetworkBehaviourExtended, IGameModeBehaviourService
    {
        [SerializeField] private GameStartBehaviour _bootstrap;

        private IProjectilePoolService _pool;

        [Inject]
        public void Construct(IProjectilePoolService pool)
        {
            _pool = pool;
        }

        public void MoveToNextRound()
        {
            _pool.ReturnAll();
            _bootstrap.PrepareGame();
        }

        public void EndGame(TeamId winningTeamId)
        {
            _bootstrap.EndGameEveryoneRpc(winningTeamId);
        }
    }
}
