using System;
using Stilargo.Core.Animation;
using Stilargo.Core.Combat;
using Stilargo.Core.Mutants;
using Stilargo.Core.Orders;
using Stilargo.Core.Sound;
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

        // Slow enough to be seen coming.
        private const float LookDegreesPerSecond = 35f;
        // A corner the mutant is already standing at doesn't draw it anywhere; it follows the sound further back.
        private const float IgnoredCornerMetres = 2f;

        private CombatUnit _unit;
        private MutantWander _wander;
        private MutantMind _mind;
        private float _lastHealthFraction;
        private NavMeshAgent _agent;
        private MutantSettings _settings;
        private float _paceMetresPerSecond;
        private Vector3? _investigating;
        private Vector3? _detour;
        private Transform _feet;
        private float _heldUntil;
        private float _inspectedSeconds;
        private AvertedLook _look;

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

        /// <summary>Walks to <paramref name="point"/>, whatever it is after, until <see cref="EndDetour"/>; call again when it got stuck.</summary>
        public void TakeDetour(Vector3 point)
        {
            _detour = point;
            bool isThere = Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude <= SearchRepathMetres;
            if (_unit.Orders.IsIdle && !isThere)
            {
                _investigating = null;
            }
        }

        /// <summary>Goes back to chasing or searching by itself.</summary>
        public void EndDetour()
        {
            if (_detour.HasValue)
            {
                _detour = null;
                _investigating = null;
            }
        }

        /// <summary>Lets go of the house it was sent at and shambles around where it is now.</summary>
        public void StopBesieging()
        {
            _mind.StopBesieging();
        }

        public void Hear(SoundWave sound)
        {
            if (_unit != null && _unit.IsAlive && sound.Reaches(_unit.Position))
            {
                _mind.Hear(sound.SeemsToComeFrom(_unit.Position, IgnoredCornerMetres));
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
            _look = new AvertedLook(settings.ViewAngleDegrees, settings.SearchSeconds);
        }

        private void Update()
        {
            if (!IsConstructed || !_unit.IsAlive || _unit.Orders == null)
            {
                return;
            }

            // Only a turn towards a noise is made by hand; see TurnAwayFromSoldier.
            _agent.updateRotation = true;
            UpdateSenses();
            _mind.Tick(_unit.Position, Time.deltaTime);
            if (Time.time < _heldUntil)
            {
                return;
            }

            IUnitOrders orders = _unit.Orders;
            if (_detour.HasValue)
            {
                SetPace(_settings.MoveSpeedMetresPerSecond);
                TryHeadFor(orders, _detour.Value);
                return;
            }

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
            if (TryHeadFor(orders, _mind.SearchPoint.ToUnity()) || !orders.IsIdle)
            {
                _inspectedSeconds = 0f;
                TurnAwayFromSoldier();
                return;
            }

            // Someone it has seen is looked for at once; only a noise is worth bending over.
            _inspectedSeconds += Time.deltaTime;
            if (_mind.IsTrackingPrey)
            {
                transform.Rotate(Vector3.up, FullTurnDegrees * Time.deltaTime / _settings.SearchSeconds);
            }
            else if (_inspectedSeconds >= _settings.InspectSeconds && TryFindSoldier(out float towardsSoldier))
            {
                float goal = _look.BearingAt(_inspectedSeconds - _settings.InspectSeconds, towardsSoldier);
                Face(AvertedLook.Turn(Bearing, goal, towardsSoldier, LookDegreesPerSecond * Time.deltaTime));
            }
        }

        // The NavMesh agent always takes the shortest turn, which may sweep its view over the soldier who made the noise.
        private void TurnAwayFromSoldier()
        {
            Vector3 wanted = Vector3.ProjectOnPlane(_agent.desiredVelocity, Vector3.up);
            bool isTurning = !_mind.IsTrackingPrey && !_agent.isOnOffMeshLink
                && TurningStride.MustTurnFirst(transform.forward.ToNumerics(), wanted.ToNumerics());
            if (!isTurning || !TryFindSoldier(out float towardsSoldier))
            {
                return;
            }

            _agent.updateRotation = false;
            float goal = AvertedLook.BearingOf(wanted.ToNumerics());
            Face(AvertedLook.Turn(Bearing, goal, towardsSoldier, _settings.TurnDegreesPerSecond * Time.deltaTime));
            _agent.velocity = TurningStride.CarriedVelocity(transform.forward.ToNumerics(), _agent.velocity.ToNumerics()).ToUnity();
        }

        private float Bearing => transform.eulerAngles.y;

        private void Face(float bearing)
        {
            transform.rotation = Quaternion.Euler(0f, bearing, 0f);
        }

        private bool TryFindSoldier(out float bearing)
        {
            bool isFound = _mind.TryFindNearestPrey(_unit.Position, out System.Numerics.Vector3 soldier);
            bearing = AvertedLook.BearingOf(soldier - _unit.Position);
            return isFound;
        }

        // False when it is already on its way there, or has arrived.
        private bool TryHeadFor(IUnitOrders orders, Vector3 point)
        {
            if (_investigating.HasValue && Vector3.Distance(_investigating.Value, point) <= SearchRepathMetres)
            {
                return false;
            }

            _investigating = point;
            TryWalkTo(orders, point);
            return true;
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
