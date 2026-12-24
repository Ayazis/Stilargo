using System;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the one selected soldier can do with the planks on a door or a window: nail them up or tear them down.</summary>
    public sealed class BarricadeMenu
    {
        private readonly UnitSelection _selection;
        private readonly DoorSettings _settings;
        private readonly DoorActions _actions;

        public BarricadeMenu(UnitSelection selection, DoorSettings settings, DoorActions actions)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
        }

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        public bool IsWorkingOn(IBarricadable place)
        {
            DoorWork work = _actions.WorkOf(Selected);
            return work != null && work.Place == place;
        }

        public bool CanWorkOn(IBarricadable place)
        {
            ISelectable unit = Selected;
            return unit != null && (place.IsBarricaded ? _actions.CanTearDown(unit, place) : _actions.CanBarricade(unit, place));
        }

        public void WorkOn(IBarricadable place)
        {
            if (!CanWorkOn(place))
            {
                return;
            }

            if (place.IsBarricaded)
            {
                _actions.TearDown(Selected, place);
                return;
            }

            _actions.Barricade(Selected, place);
        }

        /// <param name="invitation">What planks would do here, for a soldier who has too few.</param>
        /// <param name="obstacle">What has to happen first while the place can't be barricaded.</param>
        public string TextFor(IBarricadable place, string invitation, string obstacle)
        {
            if (IsWorkingOn(place))
            {
                DoorWork work = _actions.WorkOf(Selected);
                string job = work.Job == DoorJob.Barricade ? "Barricading" : "Tearing down";
                return $"{job} · {work.Progress:P0}\nMoving cancels";
            }

            if (place.IsBarricaded)
            {
                return $"Tear down barricade\nNoise · {_settings.DoorNoiseMetres:0.#} m";
            }

            int carried = _actions.PlanksCarriedBy(Selected);
            if (Selected != null && carried < _settings.PlanksPerBarricade)
            {
                return $"{invitation}\nNeeds {_settings.PlanksPerBarricade} planks · carrying {carried}";
            }

            string planks = $"{_settings.PlanksPerBarricade} planks";
            return place.CanBarricade ? $"Barricade · {planks}\nNoise · {_settings.BarricadeNoiseMetres:0.#} m" : $"{obstacle} · {planks}";
        }
    }
}
