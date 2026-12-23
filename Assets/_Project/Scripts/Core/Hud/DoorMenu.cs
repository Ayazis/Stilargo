using System;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the one selected soldier can do with the doors nearby: open or close, peek past, and barricade outside doors.</summary>
    public sealed class DoorMenu
    {
        private readonly UnitSelection _selection;
        private readonly HouseDoors _doors;
        private readonly DoorActions _actions;
        private Func<Door, bool> _isVisible = door => true;
        private DoorPeeking _peeking;
        private DoorSlamming _slamming;
        private Func<bool> _isHunted = () => false;

        public DoorMenu(UnitSelection selection, HouseDoors doors, DoorActions actions)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
        }

        public HouseDoors Doors => _doors;

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        private DoorSettings Settings => _doors.Settings;

        /// <summary>Only doors the player can see right now can be used, e.g. on the floor the cutaway shows.</summary>
        public DoorMenu WithSight(Func<Door, bool> isVisible)
        {
            _isVisible = isVisible ?? throw new ArgumentNullException(nameof(isVisible));
            return this;
        }

        public DoorMenu WithPeeking(DoorPeeking peeking)
        {
            _peeking = peeking ?? throw new ArgumentNullException(nameof(peeking));
            return this;
        }

        /// <summary>Lets a running or hunted soldier run through an open door and slam it.</summary>
        public DoorMenu WithSlamming(DoorSlamming slamming, Func<bool> isHunted)
        {
            _slamming = slamming ?? throw new ArgumentNullException(nameof(slamming));
            _isHunted = isHunted ?? throw new ArgumentNullException(nameof(isHunted));
            return this;
        }

        public bool CanRunThrough(Door door)
        {
            ISelectable unit = Selected;
            return _slamming != null && unit != null && (unit.Orders.IsJogging || _isHunted()) && _actions.CanSlam(unit, door);
        }

        public void RunThrough(Door door)
        {
            if (CanRunThrough(door))
            {
                _slamming.RunThrough(Selected, door);
            }
        }

        public bool IsPeeking => _peeking != null && _peeking.IsPeeking;

        /// <summary>What the running peek shows; null while nobody peeks.</summary>
        public PeekView PeekView => _peeking?.View;

        /// <summary>The door being peeked past; null while nobody peeks.</summary>
        public Door PeekedDoor => IsPeeking ? _peeking.Door : null;

        /// <summary>
        /// Peeks past the door pointed at (null for none), else stops the peek going on, else peeks past the nearest
        /// shut door in reach.
        /// </summary>
        public void TogglePeek(Door pointedAt)
        {
            if (_peeking == null)
            {
                return;
            }

            Door door = CanPeek(pointedAt) ? pointedAt : _peeking.Door ?? NearestToPeek();
            if (door != null)
            {
                _peeking.Toggle(Selected, door);
            }
        }

        /// <summary>Moves a running peek's view and camera, and ends it when it can't go on.</summary>
        public void TickPeek(PeekLook look)
        {
            if (_peeking == null)
            {
                return;
            }

            _peeking.Review(Selected);
            _peeking.Look(look);
        }

        /// <summary>What the peek key does at this door; empty when it does nothing.</summary>
        public string PeekText(Door door)
        {
            if (!CanPeek(door))
            {
                return string.Empty;
            }

            return _peeking.Door == door ? "Peeking · A/D moves · W/S tilts · Q/E turns\nV · Stop peeking" : "V · Peek past the door";
        }

        public bool IsShown(Door door)
        {
            ISelectable unit = Selected;
            return unit != null && door.Spot.GroundDistanceTo(unit.Position) <= Settings.MarkerRangeMetres && _isVisible(door);
        }

        public bool CanUse(Door door)
        {
            return Selected != null && _actions.CanUse(Selected, door);
        }

        public void Use(Door door)
        {
            if (CanUse(door))
            {
                _actions.Use(Selected, door);
            }
        }

        public string UseText(Door door)
        {
            switch (door.State)
            {
                case DoorState.Broken:
                    return "Broken door";
                case DoorState.Open:
                    return Action(door, "Close door");
                default:
                    return door.IsBarricaded ? BarricadedText(door) : Action(door, "Open door");
            }
        }

        /// <summary>Only outside doors that still stand can be barricaded.</summary>
        public bool HasBarricade(Door door)
        {
            return door.IsOutside && door.State != DoorState.Broken;
        }

        public bool IsWorkingOn(Door door)
        {
            DoorWork work = _actions.WorkOf(Selected);
            return work != null && work.Door == door;
        }

        public bool CanWorkOnBarricade(Door door)
        {
            ISelectable unit = Selected;
            return unit != null && (door.IsBarricaded ? _actions.CanTearDown(unit, door) : _actions.CanBarricade(unit, door));
        }

        public void WorkOnBarricade(Door door)
        {
            if (!CanWorkOnBarricade(door))
            {
                return;
            }

            if (door.IsBarricaded)
            {
                _actions.TearDown(Selected, door);
                return;
            }

            _actions.Barricade(Selected, door);
        }

        public string BarricadeText(Door door)
        {
            ISelectable unit = Selected;
            DoorWork work = _actions.WorkOf(unit);
            if (work != null && work.Door == door)
            {
                string job = work.Job == DoorJob.Barricade ? "Barricading" : "Tearing down";
                return $"{job} · {work.Progress:P0}\nMoving cancels";
            }

            if (!door.IsBarricaded && unit != null && _actions.PlanksCarriedBy(unit) < Settings.PlanksPerBarricade)
            {
                return $"Fortify this door: mutants can't break a barricade\nNeeds {Settings.PlanksPerBarricade} planks · carrying {_actions.PlanksCarriedBy(unit)}";
            }

            if (door.IsBarricaded)
            {
                return $"Tear down barricade\nNoise · {Settings.DoorNoiseMetres:0.#} m";
            }

            string planks = $"{Settings.PlanksPerBarricade} planks";
            return door.IsShut ? $"Barricade · {planks}\nNoise · {Settings.BarricadeNoiseMetres:0.#} m" : $"Close to barricade · {planks}";
        }

        private bool CanPeek(Door door)
        {
            return _peeking != null && door != null && IsShown(door) && _peeking.CanPeek(Selected, door);
        }

        private Door NearestToPeek()
        {
            ISelectable unit = Selected;
            return _doors.All
                .Where(door => CanPeek(door) && _actions.InReach(unit, door))
                .OrderBy(door => door.Spot.GroundDistanceTo(unit.Position))
                .FirstOrDefault();
        }

        private static string BarricadedText(Door door)
        {
            return door.IsImpenetrable ? "Fortified" : $"Barricaded · {door.BarricadeFraction:P0}";
        }

        private string Action(Door door, string action)
        {
            return door.HealthFraction < 1f ? $"{action}\nDamaged · {door.HealthFraction:P0}" : $"{action}\nNoise · {Settings.DoorNoiseMetres:0.#} m";
        }
    }
}
