using System;
using System.Collections.Generic;
using Stilargo.Core.Combat;
using Stilargo.Core.Injuries;
using Stilargo.Core.Orders;
using Stilargo.Core.Mutants;
using Stilargo.Core.Soldiers;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Combat
{
    /// <summary>
    /// Feeds a unit's world state into Core's <see cref="UnitCombat"/> each frame and carries out the
    /// resulting command on the NavMeshAgent. Shared by player units and enemies. At 0 HP the unit goes down:
    /// it stops moving and fighting and bleeds out unless it is rescued.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CombatUnit : MonoBehaviour, ICombatTarget, IStealthTarget
    {
        // Covers a pivot at the body's centre, about a metre above the NavMesh, plus some slack.
        private const float NavMeshSampleRadius = 2f;
        // A chased target moving less than this does not trigger a new path request.
        private const float RepathThresholdMetres = 0.5f;
        private const float NoEffect = 1f;

        private NavMeshAgent _agent;
        private UnitCombat _combat;
        private SoldierVitals _vitals;
        private IUnitOrders _orders;
        private IReadOnlyList<ICombatTarget> _enemies;
        private readonly List<IPositionBonusSource> _bonusSources = new List<IPositionBonusSource>();
        private readonly List<IImpairment> _impairments = new List<IImpairment>();
        private System.Numerics.Vector3 _anchor;
        private Vector3 _combatDestination;
        private bool _isMovingForCombat;
        private bool _wereOrdersBusy;
        private bool _isSubscribed;
        private float _appliedSpeedMultiplier = NoEffect;
        private float _bleedMultiplier = NoEffect;
        private float _jogSpeedMultiplier = NoEffect;
        private float _lightVisibility = NoEffect;

        /// <summary>Raised once, when the unit bled out; it is destroyed right after.</summary>
        public event Action Died;

        /// <summary>Raised when the unit drops to 0 HP; it may still be rescued.</summary>
        public event Action Downed;

        /// <summary>Raised when a downed unit was saved and stands again.</summary>
        public event Action Rescued;

        public UnitCombat Combat => _combat;

        public SoldierVitals Vitals => _vitals;

        /// <summary>The soldier behind this unit; null when the setup named none.</summary>
        public Soldier Soldier { get; private set; }

        public Suppression Suppression { get; private set; }

        /// <summary>The unit's move orders: the player's or the AI's.</summary>
        public IUnitOrders Orders => _orders;

        /// <summary>The live list of everything this unit may fight; empty until <see cref="Construct"/>.</summary>
        public IReadOnlyList<ICombatTarget> Enemies => _enemies ?? (IReadOnlyList<ICombatTarget>)Array.Empty<ICombatTarget>();

        /// <summary>False while the agent is off: garrisoned, downed or not yet constructed.</summary>
        public bool CanWalk => _agent != null && _agent.enabled;

        /// <summary>True while its own legs can be moving it: not down, garrisoned, riding the ferry or climbing through a window.</summary>
        public bool IsOnFoot => IsAlive && CanWalk && !_agent.isOnOffMeshLink;

        public System.Numerics.Vector3 Position => transform.position.ToNumerics();

        public float VisibilityMultiplier => IsConstructed ? _combat.Movement.VisibilityMultiplier * _lightVisibility : NoEffect;

        public float NoiseRadiusMetres => IsAlive && CanWalk && _agent.isOnNavMesh
            ? _combat.Movement.Footsteps(_agent.velocity.magnitude, _agent.speed / _appliedSpeedMultiplier)
            : 0f;

        public float HealthFraction => _vitals.Fraction;

        public CombatProtection Protection => IsConstructed ? _combat.Protection : CombatProtection.None;

        /// <summary>True while the unit can fight; false once down or dead.</summary>
        public bool IsAlive => IsConstructed && _vitals.IsAlive;

        public bool IsDown => IsConstructed && _vitals.IsDown;

        /// <summary>While true a downed unit neither bleeds out nor wakes up.</summary>
        public bool HoldsCondition { get; set; }

        /// <summary>False for a casualty who has to stay where they lie.</summary>
        public bool CanBeCarried { get; private set; } = true;

        /// <summary>Lays the unit down, unable to stand until <see cref="Rescue"/>, and too weak to be carried.</summary>
        public void LieIll()
        {
            CanBeCarried = false;
            _vitals.KnockOut(float.MaxValue);
        }

        /// <summary>True while a teammate carries this downed unit.</summary>
        public bool IsCarried { get; private set; }

        private bool IsConstructed => _combat != null;

        private bool IsJogging => _orders != null && _orders.IsJogging;

        private bool AreOrdersBusy => _orders != null && !_orders.IsIdle;

        private void Awake()
        {
            CacheComponents();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
        }

        /// <summary>Call after the NavMesh is baked and, for player units, after SelectableUnit.Construct.</summary>
        public void Construct(CombatUnitSetup setup)
        {
            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            if (IsConstructed)
            {
                throw new InvalidOperationException($"{name} is already constructed.");
            }

            // The bootstrapper constructs units before their own Awake and OnEnable have run.
            CacheComponents();
            EnsureAgentOnNavMesh();
            _combat = setup.Combat;
            _vitals = setup.Vitals;
            _orders = setup.Orders;
            _enemies = setup.Enemies;
            _anchor = Position;
            _wereOrdersBusy = AreOrdersBusy;
            Soldier = setup.Soldier;
            Suppression = setup.Suppression;
            _impairments.Add(_vitals);
            _impairments.Add(Suppression);
            Subscribe();
        }

        /// <summary>Adds a source (cover, garrison) whose bonus is summed into this unit's combat every frame.</summary>
        public void AddBonusSource(IPositionBonusSource source)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            _bonusSources.Add(source);
        }

        /// <summary>Adds something (injury, carrying, suppression) whose penalties are multiplied in every frame.</summary>
        public void AddImpairment(IImpairment impairment)
        {
            if (impairment == null)
            {
                throw new ArgumentNullException(nameof(impairment));
            }

            _impairments.Add(impairment);
        }

        /// <summary>How many times faster than its walk the unit moves while its orders say to jog.</summary>
        public void SetJogSpeedMultiplier(float multiplier)
        {
            _jogSpeedMultiplier = multiplier;
        }

        /// <summary>Whether a light the unit carries gives it away right now.</summary>
        public bool IsShining => _lightVisibility > NoEffect;

        /// <summary>How much more visible the light it carries makes the unit; 1 without one.</summary>
        public void SetLightVisibility(float multiplier)
        {
            _lightVisibility = multiplier;
        }

        /// <summary>How fast this downed unit bleeds; lowered while a teammate gives first aid.</summary>
        public void SetBleedMultiplier(float multiplier)
        {
            _bleedMultiplier = multiplier;
        }

        public void MarkCarried()
        {
            IsCarried = true;
        }

        public void MarkPutDown()
        {
            IsCarried = false;
        }

        /// <summary>Saves a downed unit: it stands up, injured, where it is now.</summary>
        public void Rescue()
        {
            _vitals.Rescue();
        }

        public void TakeDamage(float amount)
        {
            float before = HealthFraction;
            _vitals.TakeDamage(amount);
            if (IsAlive)
            {
                _combat.Reaction?.Receive(before - HealthFraction, _combat);
                _combat.RespondToAttack(AreOrdersBusy);
            }
        }

        public void EnableHitReactions(float recovery)
        {
            var reaction = new HitReaction(recovery);
            _combat.ReactToHits(reaction);
            AddImpairment(reaction);
        }

        /// <summary>Restores this share of the unit's maximum health, capped at the maximum.</summary>
        public void HealFraction(float fractionOfMax)
        {
            _vitals.HealInShelter(fractionOfMax * _vitals.Max);
        }

        private void Update()
        {
            if (!IsConstructed)
            {
                return;
            }

            if (_vitals.IsDown)
            {
                if (!HoldsCondition)
                {
                    _vitals.Tick(Time.deltaTime, _bleedMultiplier);
                }

                return;
            }

            if (!IsAlive)
            {
                return;
            }

            _vitals.Tick(Time.deltaTime, NoEffect);
            Suppression.Tick(Time.deltaTime);
            ApplyModifiers();
            UpdateAnchorWhenOrdersFinish();
            _combat.SetPositionBonus(CurrentBonus());
            UnitCombatPose pose = new UnitCombatPose(Position, _anchor);
            CombatSituation situation = new CombatSituation(pose, AreOrdersBusy, _enemies);
            Execute(_combat.Tick(Time.deltaTime, situation));
        }

        private void ApplyModifiers()
        {
            float hitChance = NoEffect;
            float speed = _combat.Movement.SpeedMultiplier(IsJogging ? _jogSpeedMultiplier : NoEffect);
            foreach (IImpairment impairment in _impairments)
            {
                hitChance *= impairment.HitChanceMultiplier;
                speed *= impairment.MoveSpeedMultiplier;
            }

            _combat.SetHitChanceMultiplier(hitChance);
            if (Mathf.Approximately(speed, _appliedSpeedMultiplier))
            {
                return;
            }

            // Scales whatever speed the installers gave the agent, so the base speed stays theirs.
            _agent.speed = _agent.speed / _appliedSpeedMultiplier * speed;
            _appliedSpeedMultiplier = speed;
        }

        private PositionBonus CurrentBonus()
        {
            PositionBonus bonus = PositionBonus.None;
            foreach (IPositionBonusSource source in _bonusSources)
            {
                bonus = bonus.Combine(source.CurrentBonus);
            }

            return bonus;
        }

        private void UpdateAnchorWhenOrdersFinish()
        {
            bool areOrdersBusy = AreOrdersBusy;

            if (_wereOrdersBusy && !areOrdersBusy)
            {
                _anchor = Position;
            }

            _wereOrdersBusy = areOrdersBusy;
        }

        private void Execute(CombatCommand command)
        {
            // A garrisoned unit's agent is off: it holds its slot and may only shoot.
            if (!_agent.enabled)
            {
                _isMovingForCombat = false;
                return;
            }

            // ResetPath would instantly finish a crossing. Let the boat or window own movement until it is over.
            if (_agent.isOnOffMeshLink)
            {
                return;
            }

            switch (command.Action)
            {
                case CombatCommandAction.MoveTo:
                    MoveForCombat(command.Destination.ToUnity());
                    break;
                case CombatCommandAction.FollowOrders:
                    // Orders own the agent now; forget any combat path so we never reset theirs.
                    _isMovingForCombat = false;
                    break;
                default:
                    StopCombatMovement();
                    break;
            }
        }

        private void MoveForCombat(Vector3 destination)
        {
            if (_isMovingForCombat && Vector3.Distance(destination, _combatDestination) < RepathThresholdMetres)
            {
                return;
            }

            _agent.SetDestination(destination);
            _combatDestination = destination;
            _isMovingForCombat = true;
        }

        private void StopCombatMovement()
        {
            if (!_isMovingForCombat || AreOrdersBusy)
            {
                return;
            }

            _agent.ResetPath();
            _isMovingForCombat = false;
        }

        private void OnDestinationReached()
        {
            _anchor = Position;
        }

        private void OnDowned()
        {
            _combat.Interrupt();
            if (_agent.enabled && _agent.isOnOffMeshLink && _agent.currentOffMeshLinkData.owner is IOffMeshCrossing crossing)
            {
                crossing.PutDown(_agent);
            }

            // Listeners (garrison, lists) act while the agent is still on, so a garrisoned unit can step out first.
            Downed?.Invoke();
            if (_orders != null)
            {
                _orders.Stop();
            }

            _isMovingForCombat = false;
            _bleedMultiplier = NoEffect;
            _agent.enabled = false;
        }

        private void OnRescued()
        {
            IsCarried = false;
            CanBeCarried = true;
            EnsureAgentOnNavMesh();
            _anchor = Position;
            Rescued?.Invoke();
        }

        private void OnBledOut()
        {
            // Listeners (selection, enemy lists) must drop this unit before it is destroyed.
            Died?.Invoke();
            enabled = false;
            Destroy(gameObject);
        }

        private void CacheComponents()
        {
            if (_agent == null)
            {
                _agent = GetComponent<NavMeshAgent>();
            }
        }

        private void EnsureAgentOnNavMesh()
        {
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                return;
            }

            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, NavMeshSampleRadius, NavMesh.AllAreas))
            {
                throw new InvalidOperationException($"{name} at {transform.position} is not on the NavMesh.");
            }

            _agent.enabled = true;
            _agent.Warp(hit.position);
        }

        private void Subscribe()
        {
            if (!IsConstructed || _isSubscribed)
            {
                return;
            }

            _vitals.Died += OnBledOut;
            _vitals.Downed += OnDowned;
            _vitals.Rescued += OnRescued;

            if (_orders != null)
            {
                _orders.DestinationReached += OnDestinationReached;
            }

            _isSubscribed = true;
        }

        private void Unsubscribe()
        {
            if (!_isSubscribed)
            {
                return;
            }

            _vitals.Died -= OnBledOut;
            _vitals.Downed -= OnDowned;
            _vitals.Rescued -= OnRescued;

            if (_orders != null)
            {
                _orders.DestinationReached -= OnDestinationReached;
            }

            _isSubscribed = false;
        }
    }
}
