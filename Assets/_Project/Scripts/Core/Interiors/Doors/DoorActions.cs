using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// What a soldier can do with a door. Like a search container, a click out of reach only walks the soldier
    /// there; the player commits to the noise with a second click. Barricading takes planks and time, works from
    /// either side like everything else, and any move order cancels it.
    /// </summary>
    public sealed class DoorActions
    {
        // A soldier sent to a door stops this share of the reach in front of it, so it is safely within reach.
        private const float ApproachShareOfReach = 0.6f;

        private readonly HouseDoors _doors;
        private readonly IReadOnlyDictionary<ISelectable, UnitCombat> _combat;
        private readonly Dictionary<ISelectable, DoorWork> _work = new Dictionary<ISelectable, DoorWork>();
        private Func<Door, bool> _isDoorwayOccupied = door => false;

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

        public bool InReach(ISelectable unit, Door door)
        {
            return door.Spot.GroundDistanceTo(unit.Position) <= Settings.UseReachMetres;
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
            return IsFree(unit) && (door.CanOpen || door.CanClose && !_isDoorwayOccupied(door));
        }

        public bool CanBarricade(ISelectable unit, Door door)
        {
            return IsFree(unit) && door.CanBarricade && _combat[unit].Gear.Planks >= Settings.PlanksPerBarricade;
        }

        public bool CanTearDown(ISelectable unit, Door door)
        {
            return IsFree(unit) && door.IsBarricaded;
        }

        public void Use(ISelectable unit, Door door)
        {
            if (!CanUse(unit, door) || WalkedUp(unit, door))
            {
                return;
            }

            bool isChanged = door.IsShut ? door.TryOpen() : door.TryClose();
            if (isChanged)
            {
                ReachFor(unit, door);
                NoiseMade?.Invoke(door.Spot.Centre, Settings.DoorNoiseMetres);
            }
        }

        public void Barricade(ISelectable unit, Door door)
        {
            if (CanBarricade(unit, door) && !WalkedUp(unit, door))
            {
                Start(unit, new DoorWork(door, DoorJob.Barricade, Settings.BarricadeSeconds));
            }
        }

        public void TearDown(ISelectable unit, Door door)
        {
            if (CanTearDown(unit, door) && !WalkedUp(unit, door))
            {
                Start(unit, new DoorWork(door, DoorJob.TearDown, Settings.TearDownSeconds));
            }
        }

        public void Tick(float seconds)
        {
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

        /// <summary>The gesture of a hand going to the door.</summary>
        public void ReachFor(ISelectable unit, Door door)
        {
            _combat[unit].UseHands(HandAction.Reach, door.Spot.Centre);
        }

        /// <summary>Out of reach, the soldier walks to the door on the side it is on, and the click does nothing else.</summary>
        public bool WalkedUp(ISelectable unit, Door door)
        {
            if (InReach(unit, door))
            {
                return false;
            }

            unit.Orders.MoveTo(door.Spot.InFrontOn(unit.Position, Settings.UseReachMetres * ApproachShareOfReach));
            return true;
        }

        private void Start(ISelectable unit, DoorWork work)
        {
            _work.Add(unit, work);
            _combat[unit].UseHands(HandAction.Force, work.Door.Spot.Centre);
            NoiseMade?.Invoke(work.Door.Spot.Centre, Settings.BarricadeNoiseMetres);
        }

        private bool IsStillWorking(ISelectable unit, DoorWork work)
        {
            if (!unit.Orders.IsIdle || !InReach(unit, work.Door))
            {
                return false;
            }

            return work.Job == DoorJob.Barricade
                ? work.Door.CanBarricade && _combat[unit].Gear.Planks >= Settings.PlanksPerBarricade
                : work.Door.IsBarricaded;
        }

        private void Finish(ISelectable unit, DoorWork work)
        {
            SurvivorGear gear = _combat[unit].Gear;
            if (work.Job == DoorJob.Barricade)
            {
                gear.TryUsePlanks(Settings.PlanksPerBarricade);
                work.Door.Barricade();
                NoiseMade?.Invoke(work.Door.Spot.Centre, Settings.BarricadeNoiseMetres);
                return;
            }

            int planks = work.Door.TearDownBarricade();
            for (int plank = 0; plank < planks; plank++)
            {
                gear.TryPack(PackItem.Plank);
            }

            NoiseMade?.Invoke(work.Door.Spot.Centre, Settings.DoorNoiseMetres);
        }
    }
}
