using System;
using System.Linq;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the selected soldiers can do with the planks on a door or a window: the nearest one who can nails them up or tears them down.</summary>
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

        public bool IsWorkingOn(IBarricadable place)
        {
            return WorkOn(place) != null;
        }

        /// <param name="isPlaced">Who of the selected is on the right side of it to work on it; everybody without this.</param>
        public bool CanStartOn(IBarricadable place, Func<ISelectable, bool> isPlaced = null)
        {
            return WorkerFor(place, isPlaced) != null;
        }

        public void StartOn(IBarricadable place, Func<ISelectable, bool> isPlaced = null)
        {
            ISelectable worker = WorkerFor(place, isPlaced);
            if (worker == null)
            {
                return;
            }

            if (place.IsBarricaded)
            {
                _actions.TearDown(worker, place);
                return;
            }

            _actions.Barricade(worker, place);
        }

        /// <param name="invitation">What planks would do here, for a soldier who has too few.</param>
        /// <param name="obstacle">What has to happen first while the place can't be barricaded.</param>
        public string TextFor(IBarricadable place, string invitation, string obstacle)
        {
            DoorWork work = WorkOn(place);
            if (work != null)
            {
                string job = work.Job == DoorJob.Barricade ? "Barricading" : "Tearing down";
                return $"{job} · {work.Progress:P0}\nMoving cancels";
            }

            if (place.IsBarricaded)
            {
                return $"Tear down barricade\nNoise · {_settings.DoorNoiseMetres:0.#} m";
            }

            int carried = _selection.Selected.Select(_actions.PlanksCarriedBy).DefaultIfEmpty().Max();
            if (_selection.Selected.Count > 0 && carried < _settings.PlanksPerBarricade)
            {
                return $"{invitation}\nNeeds {_settings.PlanksPerBarricade} planks · carrying {carried}";
            }

            string planks = $"{_settings.PlanksPerBarricade} planks";
            return place.CanBarricade ? $"Barricade · {planks}\nNoise · {_settings.BarricadeNoiseMetres:0.#} m" : $"{obstacle} · {planks}";
        }

        private DoorWork WorkOn(IBarricadable place)
        {
            return _selection.Selected.Select(_actions.WorkOf).FirstOrDefault(work => work != null && work.Place == place);
        }

        // Null when nobody can, or when one of them is at it already.
        private ISelectable WorkerFor(IBarricadable place, Func<ISelectable, bool> isPlaced)
        {
            if (IsWorkingOn(place))
            {
                return null;
            }

            bool CanWork(ISelectable unit)
            {
                return (isPlaced == null || isPlaced(unit))
                    && (place.IsBarricaded ? _actions.CanTearDown(unit, place) : _actions.CanBarricade(unit, place));
            }

            ISelectable nearest = _selection.NearestTo(place.Spot.Centre, CanWork);
            return nearest != null && CanWork(nearest) ? nearest : null;
        }
    }
}
