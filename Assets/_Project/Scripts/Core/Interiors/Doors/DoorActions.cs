using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// What a soldier can do with a door. Told to open or close one out of reach, the soldier walks there and does
    /// it; any other order cancels that. Barricading, of a door or a window, takes planks and time, only walks the soldier there on a click out of reach, and any move order cancels it.
    /// </summary>
    public sealed class DoorActions
    {
        // A soldier sent to a door stops this share of the reach in front of it, so it is safely within reach.
        private const float ApproachShareOfReach = 0.6f;

        private readonly HouseDoors _doors;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _combat;
        private readonly Dictionary<ISelectable, DoorWork> _work = new Dictionary<ISelectable, DoorWork>();
        private readonly Dictionary<ISelectable, PendingDoorUse> _pendingUses = new Dictionary<ISelectable, PendingDoorUse>();
        private Func<Door, bool> _isDoorwayOccupied = door => false;
        private Func<ISelectable, bool> _canForceLocks = unit => true;

        public DoorActions(HouseDoors doors, IReadOnlyDictionary<ISelectable, UnitCombat> combat)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        }

        /// <summary>Where a door made a sound, and how far it carries.</summary>
        public event Action<Vector3, float> NoiseMade;

        private DoorSettings Settings => _doors.Settings;

        /// <summary>A door can't swing shut on someone standing in its doorway.</summary>
        public DoorActions WithDoorwayCheck(Func<Door, bool> isDoorwayOccupied)
        {
            _isDoorwayOccupied = isDoorwayOccupied ?? throw new ArgumentNullException(nameof(isDoorwayOccupied));
            return this;
        }

        /// <summary>Who is strong enough to break a locked door open; everybody without this.</summary>
        public DoorActions WithForcingBy(Func<ISelectable, bool> canForceLocks)
        {
            _canForceLocks = canForceLocks ?? throw new ArgumentNullException(nameof(canForceLocks));
            return this;
        }

        public bool InReach(ISelectable unit, IBarricadable place)
        {
            return place.CanWorkFrom(unit.Position) && place.Spot.GroundDistanceTo(unit.Position) <= Settings.UseReachMetres;
        }

        public int PlanksCarriedBy(ISelectable unit)
        {
            return unit != null && _combat.TryGetValue(unit, out UnitCombat combat) && combat.Gear != null ? combat.Gear.Planks : 0;
        }

        public DoorWork WorkOf(ISelectable unit)
        {
            return unit != null && _work.TryGetValue(unit, out DoorWork work) ? work : null;
        }

        public bool CanUse(ISelectable unit, Door door)
        {
            return IsFree(unit) && (door.CanOpen || door.CanClose && !_isDoorwayOccupied(door) || CanForceLock(unit, door));
        }

        public bool CanForceLock(ISelectable unit, Door door)
        {
            return IsFree(unit) && door.IsLocked && _canForceLocks(unit);
        }

        private void ForceLock(ISelectable unit, Door door)
        {
            if (!WalkedUp(unit, door))
            {
                Start(unit, new DoorWork(door, DoorJob.ForceLock, Settings.ForceLockSeconds));
            }
        }

        public bool CanSlam(ISelectable unit, Door door)
        {
            return IsFree(unit) && door.CanClose;
        }

        /// <summary>Shuts the door hard behind a soldier who is through it; false while it can't swing yet.</summary>
        public bool TrySlam(ISelectable unit, Door door)
        {
            if (!CanSlam(unit, door) || !InReach(unit, door) || _isDoorwayOccupied(door) || !door.TrySlam())
            {
                return false;
            }

            ReachFor(unit, door.Spot.Centre);
            NoiseMade?.Invoke(door.Spot.Centre, Settings.SlamNoiseMetres);
            return true;
        }

        public bool CanBarricade(ISelectable unit, IBarricadable place)
        {
            return IsFree(unit) && place.CanBarricade && _combat[unit].Gear.Planks >= Settings.PlanksPerBarricade;
        }

        public bool CanTearDown(ISelectable unit, IBarricadable place)
        {
            return IsFree(unit) && place.IsBarricaded;
        }

        public void Use(ISelectable unit, Door door)
        {
            if (!CanUse(unit, door))
            {
                return;
            }

            _pendingUses.Remove(unit);
            if (door.IsLocked)
            {
                ForceLock(unit, door);
                return;
            }

            if (!CanCloseFromHere(unit, door) && WalkedUp(unit, door))
            {
                _pendingUses[unit] = new PendingDoorUse(door, door.IsShut, unit.Orders.OrdersGiven);
                return;
            }

            OpenOrClose(unit, door);
        }

        public void Barricade(ISelectable unit, IBarricadable place)
        {
            if (CanBarricade(unit, place) && !WalkedUp(unit, place))
            {
                Start(unit, new DoorWork(place, DoorJob.Barricade, Settings.BarricadeSeconds));
            }
        }

        public void TearDown(ISelectable unit, IBarricadable place)
        {
            if (CanTearDown(unit, place) && !WalkedUp(unit, place))
            {
                Start(unit, new DoorWork(place, DoorJob.TearDown, Settings.TearDownSeconds));
            }
        }

        public void Tick(float seconds)
        {
            FinishWalksToDoors();
            foreach (KeyValuePair<ISelectable, DoorWork> pair in _work.ToList())
            {
                ISelectable unit = pair.Key;
                DoorWork work = pair.Value;
                if (!IsStillWorking(unit, work))
                {
                    _work.Remove(unit);
                    continue;
                }

                work.Tick(seconds);
                if (work.IsDone)
                {
                    _work.Remove(unit);
                    Finish(unit, work);
                }
            }
        }

        /// <summary>Whether the soldier can use a door at all and isn't busy with a barricade.</summary>
        public bool IsFree(ISelectable unit)
        {
            return unit != null && _combat.TryGetValue(unit, out UnitCombat combat) && combat.Gear != null && !_work.ContainsKey(unit);
        }

        public Posture PostureOf(ISelectable unit)
        {
            return _combat[unit].Movement.Current;
        }

        public void Choose(ISelectable unit, Posture posture)
        {
            _combat[unit].Movement.Choose(posture);
        }

        /// <summary>The gesture of a hand going to a door or whatever else is at <paramref name="point"/>.</summary>
        public void ReachFor(ISelectable unit, Vector3 point)
        {
            _combat[unit].UseHands(HandAction.Reach, point);
        }

        /// <summary>Out of reach, the soldier walks up to it, to the side it is on unless only one will do, and the click does nothing else.</summary>
        public bool WalkedUp(ISelectable unit, IBarricadable place)
        {
            if (InReach(unit, place))
            {
                return false;
            }

            unit.Orders.MoveTo(place.StandPoint(unit.Position, Settings.UseReachMetres * ApproachShareOfReach));
            return true;
        }

        private void OpenOrClose(ISelectable unit, Door door)
        {
            bool isChanged = door.IsShut ? door.TryOpen() : door.TryClose();
            if (isChanged)
            {
                ReachFor(unit, door.Spot.Centre);
                NoiseMade?.Invoke(door.Spot.Centre, Settings.DoorNoiseMetres);
            }
        }

        // A soldier who arrives while someone stands in the doorway waits there and shuts it once it is clear.
        private void FinishWalksToDoors()
        {
            foreach (KeyValuePair<ISelectable, PendingDoorUse> pair in _pendingUses.ToList())
            {
                ISelectable unit = pair.Key;
                PendingDoorUse use = pair.Value;
                bool isCancelled = unit.Orders.OrdersGiven != use.OrdersGiven || use.Door.IsShut != use.IsOpening;
                if (isCancelled || unit.Orders.IsIdle && !InReach(unit, use.Door))
                {
                    _pendingUses.Remove(unit);
                }
                else if (unit.Orders.IsIdle && CanUse(unit, use.Door))
                {
                    _pendingUses.Remove(unit);
                    OpenOrClose(unit, use.Door);
                }
            }
        }

        // Closing never makes a soldier shift position to line up with the doorway.
        private bool CanCloseFromHere(ISelectable unit, Door door)
        {
            return door.CanClose && door.Spot.GroundDistanceTo(unit.Position) <= Settings.CloseReachMetres;
        }

        private void Start(ISelectable unit, DoorWork work)
        {
            _pendingUses.Remove(unit);
            _work.Add(unit, work);
            _combat[unit].UseHands(HandAction.Force, work.Place.Spot.Centre);
            NoiseMade?.Invoke(work.Place.Spot.Centre, Settings.BarricadeNoiseMetres);
        }

        private bool IsStillWorking(ISelectable unit, DoorWork work)
        {
            if (!unit.Orders.IsIdle || !InReach(unit, work.Place))
            {
                return false;
            }

            switch (work.Job)
            {
                case DoorJob.Barricade:
                    return work.Place.CanBarricade && _combat[unit].Gear.Planks >= Settings.PlanksPerBarricade;
                case DoorJob.ForceLock:
                    return work.Door.IsLocked;
                default:
                    return work.Place.IsBarricaded;
            }
        }

        private void Finish(ISelectable unit, DoorWork work)
        {
            if (work.Job == DoorJob.ForceLock)
            {
                work.Door.ForceLock();
                NoiseMade?.Invoke(work.Place.Spot.Centre, Settings.ForceLockNoiseMetres);
                return;
            }

            SurvivorGear gear = _combat[unit].Gear;
            if (work.Job == DoorJob.Barricade)
            {
                gear.TryUsePlanks(Settings.PlanksPerBarricade);
                work.Place.Barricade();
                NoiseMade?.Invoke(work.Place.Spot.Centre, Settings.BarricadeNoiseMetres);
                return;
            }

            int planks = work.Place.TearDownBarricade();
            for (int plank = 0; plank < planks; plank++)
            {
                gear.TryPack(PackItem.Plank);
            }

            NoiseMade?.Invoke(work.Place.Spot.Centre, Settings.DoorNoiseMetres);
        }
    }
}
