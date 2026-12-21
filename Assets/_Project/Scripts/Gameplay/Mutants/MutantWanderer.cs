using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Core.Orders;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Mutants
{
    /// <summary>
    /// Lets an idle mutant shamble around its group's home. As soon as it sees prey it drops its wander
    /// orders, so the aggressive combat stance takes over and chases. Keeps its senses facing where the body
    /// faces, and provokes them when the mutant is shot at or hurt.
    /// </summary>
    public sealed class MutantWanderer : MonoBehaviour, ITakedownVictim
    {
        private const float DestinationSnapMetres = 4f;
        private const float SearchRepathMetres = 0.75f;
        private const float FullTurnDegrees = 360f;

        private CombatUnit _unit;
        private MutantWander _wander;
        private MutantMind _mind;
        private float _lastHealthFraction;
        private NavMeshAgent _agent;
        private MutantSettings _settings;
        private float _paceMetresPerSecond;
        private Vector3? _investigating;
        private Transform _feet;
        private float _heldUntil;

        public MutantMind Mind => _mind;
        public Vector3 Feet => _feet.position;
        public bool CanKnockOut => _unit != null && _unit.IsAlive && _mind.IsUnaware;
        public ICombatTarget Target => _unit;
        public System.Numerics.Vector3 Facing => transform.forward.ToNumerics();
        public float Health => _unit.Vitals.Current;
        public bool IsUnaware => _mind.IsUnaware;
        public bool IsTakenDown { get; private set; }

        public void Hold(float seconds)
        {
            _heldUntil = Time.time + seconds;
            _investigating = null;
            if (_unit.Orders != null)
            {
                StopWandering(_unit.Orders);
            }
        }

        public void TakeDown()
        {
            IsTakenDown = true;
        }

        public bool TryKnockOut()
        {
            if (!CanKnockOut)
            {
                return false;
            }

            _unit.Vitals.KnockOut(_settings.KnockOutSeconds);
            return true;
        }

        private bool IsConstructed => _unit != null;

        public void Construct(CombatUnit unit, MutantWander wander, MutantMind mind)
        {
            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            _unit = unit != null ? unit : throw new ArgumentNullException(nameof(unit));
            _wander = wander ?? throw new ArgumentNullException(nameof(wander));
            _mind = mind ?? throw new ArgumentNullException(nameof(mind));
            _lastHealthFraction = unit.HealthFraction;
            _feet = GroundRing.Of(unit.gameObject);
        }

        /// <summary>Walks to the search point again, e.g. once a door that stood in the way gives.</summary>
        public void Repath()
        {
            _investigating = null;
        }

        public void Hear(System.Numerics.Vector3 point, float radiusMetres)
        {
            if (_unit != null && _unit.IsAlive)
            {
                _mind.Hear(_unit.Position, point, radiusMetres);
            }
        }

        public void HearLoud(System.Numerics.Vector3 point, float radiusMetres)
        {
            if (_unit != null && _unit.IsAlive)
            {
                _mind.HearLoud(_unit.Position, point, radiusMetres);
            }
        }

        /// <summary>
        /// Makes the mutant shamble while it wanders and walk faster while it chases; its agent must be at the chase speed.
        /// </summary>
        public void UsePaces(MutantSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _agent = GetComponent<NavMeshAgent>();
            _paceMetresPerSecond = settings.MoveSpeedMetresPerSecond;
        }

        private void Update()
        {
            if (!IsConstructed || !_unit.IsAlive || _unit.Orders == null)
            {
                return;
            }

            UpdateSenses();
            _mind.Tick(_unit.Position, Time.deltaTime);
            if (Time.time < _heldUntil)
            {
                return;
            }

            IUnitOrders orders = _unit.Orders;
            if (_mind.IsChasing)
            {
                _investigating = null;
                SetPace(_settings.MoveSpeedMetresPerSecond);
                StopWandering(orders);
                return;
            }

            if (_mind.IsSearching)
            {
                Investigate(orders);
                return;
            }

            if (_investigating.HasValue)
            {
                StopWandering(orders);
                _investigating = null;
            }

            SetPace(_settings.WanderSpeedMetresPerSecond);
            if (!orders.IsIdle)
            {
                return;
            }

            if (_mind.TryFindNearestPrey(_unit.Position, out System.Numerics.Vector3 prey))
            {
                _wander.DriftHomeToward(prey);
            }

            if (_wander.TryNextDestination(Time.deltaTime, out System.Numerics.Vector3 destination))
            {
                TryWalkTo(orders, destination.ToUnity());
            }
        }

        // A noise can change the destination halfway through a patrol. Once there, look around.
        private void Investigate(IUnitOrders orders)
        {
            float speed = Mathf.Lerp(_settings.WanderSpeedMetresPerSecond, _settings.MoveSpeedMetresPerSecond, _mind.Suspicion);
            SetPace(speed);
            Vector3 point = _mind.SearchPoint.ToUnity();
            if (!_investigating.HasValue || Vector3.Distance(_investigating.Value, point) > SearchRepathMetres)
            {
                _investigating = point;
                TryWalkTo(orders, point);
                return;
            }

            if (orders.IsIdle)
            {
                transform.Rotate(Vector3.up, FullTurnDegrees * Time.deltaTime / _settings.SearchSeconds);
            }
        }

        // Scaled by the ratio, not assigned: injuries and suppression have already slowed the agent's speed.
        private void SetPace(float metresPerSecond)
        {
            if (Mathf.Approximately(metresPerSecond, _paceMetresPerSecond))
            {
                return;
            }

            _agent.speed *= metresPerSecond / _paceMetresPerSecond;
            _paceMetresPerSecond = metresPerSecond;
        }

        // Shots aimed at the mutant (hit or miss) leave a threat in its suppression; turret hits only show as lost health.
        private void UpdateSenses()
        {
            MutantSenses senses = _mind.Senses;
            senses.Face(transform.forward.ToNumerics());
            bool wasHurt = _unit.HealthFraction < _lastHealthFraction;
            _lastHealthFraction = _unit.HealthFraction;
            if (wasHurt || _unit.Suppression.HasThreat)
            {
                senses.Provoke();
            }
        }

        // A wander point off the map or inside a building is skipped; the next stop picks another.
        private static void TryWalkTo(IUnitOrders orders, Vector3 destination)
        {
            if (!NavMesh.SamplePosition(destination, out NavMeshHit hit, DestinationSnapMetres, NavMesh.AllAreas))
            {
                return;
            }

            orders.MoveTo(hit.position.ToNumerics());
        }

        private static void StopWandering(IUnitOrders orders)
        {
            if (orders.IsIdle)
            {
                return;
            }

            orders.Stop();
        }
    }
}
