using Tanks.Shared.Entities;
using Tanks.Shared.Generation;
using Tanks.Shared.Items;
using Tanks.Shared.Items.Pickups;
using Tanks.Shared.Weapons;
using Unity.Behavior;
using UnityEngine;
using VContainer;

namespace Tanks.Server.AI
{
    [RequireComponent(typeof(BehaviorGraphAgent))]
    public sealed class AgentGraphInitializer : MonoBehaviour
    {
        [SerializeField] private BehaviorGraph _graph;
        [SerializeField] private EntityBehaviour _entity;
        [SerializeField] private AgentNavigationComponent _navigation;
        [SerializeField] private AgentTurretComponent _turret;
        [SerializeField] private WeaponHolderBehaviour _weaponHolder;
        [SerializeField] private bool _deferGraphAssignment;

        [Inject]
        public void Construct(IObjectResolver resolver)
        {
            resolver.TryResolve(out IPickupSpawnBehaviour pickups);
            resolver.TryResolve(out IItemDatabase items);
            resolver.TryResolve(out IBotDangerZoneService dangerZone);
            resolver.TryResolve(out ICurrentTilemapService tilemap);

            BotRoutePolicy travel = dangerZone is null
                ? null
                : new BotRoutePolicy(dangerZone, _entity, escape: false);
            BotRoutePolicy escape = dangerZone is null
                ? null
                : new BotRoutePolicy(dangerZone, _entity, escape: true);

            if (_navigation)
            {
                _navigation.Initialize(travel, escape, tilemap, pickups, items);
                _navigation.Combat.Initialize(GetComponent<Rigidbody2D>());
            }
        }

        private void Awake()
        {
            if (_deferGraphAssignment == false)
            {
                AssignGraph(GetComponent<BehaviorGraphAgent>());
            }
        }

        public void AssignGraph(BehaviorGraphAgent agent)
        {
            agent.Graph = _graph;

            agent.SetVariableValue("Self", gameObject);
            agent.SetVariableValue("EntitySelf", _entity);
            agent.SetVariableValue("Navigation", _navigation);
            agent.SetVariableValue("Turret", _turret);
            agent.SetVariableValue("WeaponHolder", _weaponHolder);
        }
    }
}
