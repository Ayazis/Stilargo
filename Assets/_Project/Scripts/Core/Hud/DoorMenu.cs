using System;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the selected soldiers can do with the doors nearby: the nearest one opens, closes or barricades, and all of them run through together.</summary>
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
            return _slamming != null
                && _selection.Selected.Any(unit => (unit.Orders.IsJogging || _isHunted()) && _actions.CanSlam(unit, door));
        }

        public void RunThrough(Door door)
        {
            if (CanRunThrough(door))
            {
                _slamming.RunThrough(_selection.Selected, door);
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
            return _selection.Selected.Any(unit => door.Spot.GroundDistanceTo(unit.Position) <= Settings.MarkerRangeMetres) && _isVisible(door);
        }

        public bool CanUse(Door door)
        {
            return ForceOn(door) == null && _actions.CanUse(UserOf(door), door);
        }

        public void Use(Door door)
        {
            if (CanUse(door))
            {
                _actions.Use(UserOf(door), door);
            }
        }

        public string UseText(Door door)
        {
            string text = StateText(door);
            return door.Name.Length == 0 ? text : $"{door.Name} · {text}";
        }

        private string StateText(Door door)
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
            DoorWork work = ForceOn(door);
            if (work != null)
            {
                return $"Forcing the door · {work.Progress:P0}\nMoving cancels";
            }

            return _actions.CanForceLock(UserOf(door), door)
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
            return _barricades.CanStartOn(door);
        }

        public void WorkOnBarricade(Door door)
        {
            _barricades.StartOn(door);
        }

        public string BarricadeText(Door door)
        {
            string invitation = Settings.BarricadesCanBreak
                ? "Fortify this door: a barricade keeps mutants out for a while"
                : "Fortify this door: mutants can't break a barricade";
            return _barricades.TextFor(door, invitation, "Close to barricade");
        }

        private ISelectable UserOf(Door door)
        {
            return _selection.NearestTo(door.Spot.Centre, unit => _actions.CanUse(unit, door));
        }

        // One soldier forcing a lock is enough; the others leave it alone.
        private DoorWork ForceOn(Door door)
        {
            return _selection.Selected.Select(_actions.WorkOf).FirstOrDefault(work => work != null && work.Door == door && work.Job == DoorJob.ForceLock);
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
