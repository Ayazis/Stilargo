using System;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the one selected soldier can do with the doors nearby: open or close, and barricade outside doors.</summary>
    public sealed class DoorMenu
    {
        private readonly UnitSelection _selection;
        private readonly HouseDoors _doors;
        private readonly DoorActions _actions;
        private readonly BarricadeMenu _barricades;
        private Func<Door, bool> _isVisible = door => true;
        private PeekMenu _peeks;
        private DoorSlamming _slamming;
        private Func<bool> _isHunted = () => false;

        public DoorMenu(UnitSelection selection, HouseDoors doors, DoorActions actions)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _barricades = new BarricadeMenu(selection, doors.Settings, actions);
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

        public DoorMenu WithPeeking(PeekMenu peeks)
        {
            _peeks = peeks ?? throw new ArgumentNullException(nameof(peeks));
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

        /// <summary>What the peek key does at this door; empty when it does nothing.</summary>
        public string PeekText(Door door)
        {
            return _peeks == null ? string.Empty : _peeks.TextFor(_peeks.Places.At(door), door.IsShut ? "Peek past the door" : "Peek round the doorway");
        }

        /// <summary>How the door can be peeked past now; null without peeking.</summary>
        public IPeekPlace PeekPlaceOf(Door door)
        {
            return _peeks?.Places.At(door);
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
                case DoorState.Closed when door.IsLocked:
                    return LockedText(door);
                default:
                    return door.IsBarricaded ? BarricadedText(door) : Action(door, "Open door");
            }
        }

        /// <summary>How far a left click on the door is heard.</summary>
        public float UseNoiseMetres(Door door)
        {
            return door.IsLocked ? Settings.ForceLockNoiseMetres : Settings.DoorNoiseMetres;
        }

        private string LockedText(Door door)
        {
            DoorWork work = _actions.WorkOf(Selected);
            if (work != null && work.Door == door)
            {
                return $"Forcing the door · {work.Progress:P0}\nMoving cancels";
            }

            return _actions.CanForceLock(Selected, door)
                ? $"Locked · Force the door\nNoise · {UseNoiseMetres(door):0.#} m"
                : "Locked";
        }

        /// <summary>Only outside doors that still stand can be barricaded.</summary>
        public bool HasBarricade(Door door)
        {
            return door.IsOutside && door.State != DoorState.Broken;
        }

        public bool IsWorkingOn(Door door)
        {
            return _barricades.IsWorkingOn(door);
        }

        public bool CanWorkOnBarricade(Door door)
        {
            return _barricades.CanWorkOn(door);
        }

        public void WorkOnBarricade(Door door)
        {
            _barricades.WorkOn(door);
        }

        public string BarricadeText(Door door)
        {
            string invitation = Settings.BarricadesCanBreak
                ? "Fortify this door: a barricade keeps mutants out for a while"
                : "Fortify this door: mutants can't break a barricade";
            return _barricades.TextFor(door, invitation, "Close to barricade");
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
