using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Fortification;
using Stilargo.Core.Garrison;
using Stilargo.Core.Healing;
using Stilargo.Gameplay.Combat;
using Stilargo.Gameplay.Fog;
using Stilargo.Gameplay.Units;
using UnityEngine;
using UnityEngine.AI;

namespace Stilargo.Gameplay.Garrison
{
    /// <summary>
    /// Lets a unit walk into a building, stand in a garrison slot and leave again.
    /// While garrisoned the NavMeshAgent is off, so the unit stays put and only fires.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GarrisonOccupant : MonoBehaviour, IPositionBonusSource, IHealable, IGarrisonSeat
    {
        private const float DefaultArrivalRadiusMetres = 1.5f;
        private const float DefaultHalfHeightMetres = 1f;

        [SerializeField] private float _arrivalRadiusMetres = DefaultArrivalRadiusMetres;
        [Tooltip("Distance from feet to pivot; capsule units have their pivot at the centre.")]
        [SerializeField] private float _halfHeightMetres = DefaultHalfHeightMetres;

        private GarrisonOccupantSetup _setup;
        private NavMeshAgent _agent;
        private VisionSourceComponent _visionSource;
        private Transform _transform;
        private GarrisonBuilding _pendingBuilding;
        private GarrisonBuilding _occupiedBuilding;
        private RooftopVision _rooftopVision;
        private IHealable _patient;

        public bool IsGarrisoned => CurrentSlot != null;

        public GarrisonSlot CurrentSlot { get; private set; }

        /// <summary>The building the unit holds a slot in; null while it is outside.</summary>
        public GarrisonBuilding OccupiedBuilding => _occupiedBuilding;

        public PositionBonus CurrentBonus => IsGarrisoned ? SlotBonus(CurrentSlot).Combine(BuildingBonus()) : PositionBonus.None;

        /// <summary>True while the unit holds a slot in the building or is walking to its door to take one.</summary>
        public bool IsBoundFor(GarrisonBuilding building)
        {
            return building != null && (building == _occupiedBuilding || building == _pendingBuilding);
        }

        /// <summary>Lets the unit recover while it rests in a slot; without a patient it does not heal.</summary>
        public void RestAs(IHealable patient)
        {
            _patient = patient ?? throw new ArgumentNullException(nameof(patient));
        }

        public bool IsOnTeam(Team team)
        {
            return _patient != null && _patient.IsOnTeam(team);
        }

        public void HealFraction(float fractionOfMax)
        {
            if (_patient != null)
            {
                _patient.HealFraction(fractionOfMax);
            }
        }

        public void Construct(GarrisonOccupantSetup setup)
        {
            if (setup == null)
            {
                throw new ArgumentNullException(nameof(setup));
            }

            if (_setup != null)
            {
                throw new InvalidOperationException($"{nameof(GarrisonOccupant)} is already constructed.");
            }

            _setup = setup;
            CacheComponents();
            if (setup.Windows != null)
            {
                FightFromWindows(setup.Windows);
            }
        }

        /// <summary>Walks to the entrance and takes a free slot; stays at the entrance when the building is full.</summary>
        public void Enter(GarrisonBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            RequireConstructed();
            if (building == _occupiedBuilding)
            {
                return;
            }

            Leave();
            _pendingBuilding = building;
            _setup.Orders.MoveTo(building.Entrance);
        }

        /// <summary>Steps to another free slot of the building it is in, e.g. a window facing the enemy; false when it can't.</summary>
        public bool MoveToSlot(GarrisonSlot slot)
        {
            if (slot == null)
            {
                throw new ArgumentNullException(nameof(slot));
            }

            if (_occupiedBuilding == null || !_occupiedBuilding.TryMove(this, slot))
            {
                return false;
            }

            UnregisterRooftopVision();
            TakeSlot(slot);
            return true;
        }

        /// <summary>Leaves the current building, or cancels walking to one.</summary>
        public void Leave()
        {
            _pendingBuilding = null;
            if (_occupiedBuilding == null)
            {
                return;
            }

            GarrisonBuilding building = _occupiedBuilding;
            UnregisterRooftopVision();
            _setup.RooftopBody?.StepOff();
            building.Release(this);
            _occupiedBuilding = null;
            CurrentSlot = null;

            Vector3 entrance = building.Entrance.ToUnity();
            _transform.position = StandingPivot(entrance);
            _agent.enabled = true;
            _agent.Warp(entrance);
        }

        private void Awake()
        {
            CacheComponents();
        }

        // Construct can run before Awake when the bootstrapper wires scene objects, so both paths cache.
        private void CacheComponents()
        {
            if (_transform != null)
            {
                return;
            }

            _transform = transform;
            _agent = GetComponent<NavMeshAgent>();
            _visionSource = GetComponent<VisionSourceComponent>();
        }

        private void Update()
        {
            if (_pendingBuilding == null || !HasReachedEntrance())
            {
                return;
            }

            GarrisonBuilding building = _pendingBuilding;
            _pendingBuilding = null;
            if (building.TryOccupy(this, out GarrisonSlot slot))
            {
                Occupy(building, slot);
            }
        }

        // A dying or deactivated unit must free its slot and rooftop vision.
        private void OnDisable()
        {
            if (_setup == null)
            {
                return;
            }

            Leave();
        }

        private bool HasReachedEntrance()
        {
            Vector3 entrance = _pendingBuilding.Entrance.ToUnity();
            Vector3 position = _transform.position;
            Vector2 offset = new Vector2(entrance.x - position.x, entrance.z - position.z);
            return offset.sqrMagnitude <= _arrivalRadiusMetres * _arrivalRadiusMetres;
        }

        private void Occupy(GarrisonBuilding building, GarrisonSlot slot)
        {
            _occupiedBuilding = building;

            // Orders must be idle before the agent goes off, or they keep querying a disabled agent.
            _setup.Orders.Stop();
            _agent.enabled = false;
            TakeSlot(slot);
        }

        private void TakeSlot(GarrisonSlot slot)
        {
            CurrentSlot = slot;
            _transform.position = StandingPivot(slot.Position.ToUnity());
            _transform.rotation = Quaternion.LookRotation(slot.Facing.ToUnity(), Vector3.up);
            RegisterRooftopVision(slot);
            StandBodyIn(slot);
        }

        private void StandBodyIn(GarrisonSlot slot)
        {
            if (slot.Kind == GarrisonSlotKind.Roof)
            {
                _setup.RooftopBody?.StandOn(slot.Position.ToUnity());
                return;
            }

            _setup.RooftopBody?.StepOff();
        }

        // Shoots only through its window's arc, and moves to a window facing the nearest enemy its side can see.
        private void FightFromWindows(GarrisonCombatSettings windows)
        {
            CombatUnit unit = GetComponent<CombatUnit>();
            if (unit == null || unit.Combat == null)
            {
                throw new InvalidOperationException($"{name} needs a constructed {nameof(CombatUnit)} before it can fight from windows.");
            }

            var arc = new FireArc(windows);
            unit.Combat.UseTargetFilter(new WindowFireFilter(this, arc));
            gameObject.AddComponent<WindowGunner>().Construct(this, new WindowSwitcher(windows, arc), new VisibilityGridQuery(_setup.VisibilityGrid));
        }

        private void RegisterRooftopVision(GarrisonSlot slot)
        {
            if (slot.Kind != GarrisonSlotKind.Roof || _visionSource == null)
            {
                return;
            }

            // Read live, so the roof sight bonus follows training being switched on or off.
            _rooftopVision = new RooftopVision(_visionSource, () => SlotBonus(slot).SightMetres);
            _setup.VisibilityGrid.Register(_rooftopVision);
        }

        private void UnregisterRooftopVision()
        {
            if (_rooftopVision == null)
            {
                return;
            }

            _setup.VisibilityGrid.Unregister(_rooftopVision);
            _rooftopVision = null;
        }

        // The slot's own bonus, cut down while the building is used for training.
        private PositionBonus SlotBonus(GarrisonSlot slot)
        {
            PositionBonus bonus = _setup.Bonuses.For(slot);
            return _setup.SlotBonusScale == null || _occupiedBuilding == null
                ? bonus
                : bonus.Scaled(_setup.SlotBonusScale.SlotBonusShareFor(_occupiedBuilding));
        }

        private PositionBonus BuildingBonus()
        {
            return _setup.BuildingBonus == null ? PositionBonus.None : _setup.BuildingBonus.BonusFor(_occupiedBuilding);
        }

        private Vector3 StandingPivot(Vector3 feet)
        {
            return feet + (Vector3.up * _halfHeightMetres);
        }

        private void RequireConstructed()
        {
            if (_setup == null)
            {
                throw new InvalidOperationException($"{nameof(GarrisonOccupant)} must be constructed before use.");
            }
        }
    }
}
