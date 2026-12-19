using System;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>Buttons over the doors near the one selected soldier: open or close, and barricade outside doors.</summary>
    public sealed class DoorMenu
    {
        private readonly UnitSelection _selection;
        private readonly HouseDoors _doors;
        private readonly DoorActions _actions;
        private Func<Door, bool> _isVisible = door => true;

        public DoorMenu(UnitSelection selection, HouseDoors doors, DoorActions actions)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
        }

        public HouseDoors Doors => _doors;

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        private DoorSettings Settings => _doors.Settings;

        /// <summary>Only doors the player can see right now get buttons, e.g. on the floor the cutaway shows.</summary>
        public DoorMenu WithSight(Func<Door, bool> isVisible)
        {
            _isVisible = isVisible ?? throw new ArgumentNullException(nameof(isVisible));
            return this;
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
                    return door.IsBarricaded ? $"Barricaded · {door.BarricadeFraction:P0}" : Action(door, "Open door");
            }
        }

        /// <summary>Only outside doors that still stand can be barricaded.</summary>
        public bool HasBarricadeButton(Door door)
        {
            return door.IsOutside && door.State != DoorState.Broken;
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

            if (unit != null && !_actions.IsInside(unit, door))
            {
                return door.IsBarricaded ? "Barricaded from inside" : "Barricade from inside";
            }

            if (door.IsBarricaded)
            {
                return $"Tear down barricade\nNoise · {Settings.DoorNoiseMetres:0.#} m";
            }

            string planks = $"{Settings.PlanksPerBarricade} planks";
            return door.IsShut ? $"Barricade · {planks}\nNoise · {Settings.BarricadeNoiseMetres:0.#} m" : $"Close to barricade · {planks}";
        }

        private string Action(Door door, string action)
        {
            ISelectable unit = Selected;
            if (unit != null && !_actions.InReach(unit, door))
            {
                return $"Go to door\nthen {action.ToLowerInvariant()}";
            }

            return door.HealthFraction < 1f ? $"{action}\nDamaged · {door.HealthFraction:P0}" : $"{action}\nNoise · {Settings.DoorNoiseMetres:0.#} m";
        }
    }
}
