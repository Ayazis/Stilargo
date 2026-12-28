using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the selected soldiers can do with a window: all of them climb through, and one boards it up from inside or peeks past.</summary>
    public sealed class WindowMenu
    {
        private const string BoardInvitation = "Board up this window: it keeps mutants out for a while";
        private const string BoardObstacle = "Something is climbing in";

        private readonly UnitSelection _selection;
        private readonly BarricadeMenu _barricades;
        private readonly WindowClimbing _climbing;
        private readonly PeekMenu _peeks;

        public WindowMenu(UnitSelection selection, BarricadeMenu barricades, WindowClimbing climbing, PeekMenu peeks)
        {
            _selection = selection ?? throw new ArgumentNullException(nameof(selection));
            _barricades = barricades ?? throw new ArgumentNullException(nameof(barricades));
            _climbing = climbing ?? throw new ArgumentNullException(nameof(climbing));
            _peeks = peeks ?? throw new ArgumentNullException(nameof(peeks));
        }

        public float ClimbNoiseMetres => _climbing.NoiseMetres;

        public bool CanClimb(HouseWindow window)
        {
            return Climber(window) != null;
        }

        public void Climb(HouseWindow window)
        {
            ISelectable first = Climber(window);
            if (first == null)
            {
                return;
            }

            // Who is already on the far side stays there.
            bool isGoingOut = _climbing.IsInside(first, window);
            foreach (ISelectable unit in _selection.Selected.Where(unit => _climbing.IsInside(unit, window) == isGoingOut))
            {
                _climbing.Climb(unit, window);
            }
        }

        public bool CanBoard(HouseWindow window)
        {
            return _barricades.CanStartOn(window, unit => _climbing.IsInside(unit, window));
        }

        public void Board(HouseWindow window)
        {
            if (CanBoard(window))
            {
                _barricades.StartOn(window, unit => _climbing.IsInside(unit, window));
            }
        }

        public bool IsBoarding(HouseWindow window)
        {
            return _barricades.IsWorkingOn(window);
        }

        /// <summary>The window's state and what a left click and the peek key do.</summary>
        public string UseText(HouseWindow window, IPeekPlace peek)
        {
            var lines = new List<string> { StateText(window), ClimbText(window), _peeks.TextFor(peek, "Peek past the window") };
            return string.Join("\n", lines.Where(line => line.Length > 0));
        }

        public string BoardText(HouseWindow window)
        {
            if (_selection.Selected.Any(unit => _climbing.IsInside(unit, window)))
            {
                return _barricades.TextFor(window, BoardInvitation, BoardObstacle);
            }

            return window.IsBarricaded ? "Boarded up from inside" : string.Empty;
        }

        private string ClimbText(HouseWindow window)
        {
            ISelectable climber = Climber(window);
            if (climber != null)
            {
                return $"Climb {(_climbing.IsInside(climber, window) ? "out" : "in")}\nNoise · {ClimbNoiseMetres:0.#} m";
            }

            bool isTooHurt = _selection.Selected.Count > 0 && !window.IsBarricaded && !_selection.Selected.Any(_climbing.IsFit);
            return isTooHurt ? "You are too hurt to climb" : string.Empty;
        }

        private ISelectable Climber(HouseWindow window)
        {
            ISelectable nearest = _selection.NearestTo(window.Spot.Centre, unit => _climbing.CanClimb(unit, window));
            return nearest != null && _climbing.CanClimb(nearest, window) ? nearest : null;
        }

        private static string StateText(HouseWindow window)
        {
            if (window.IsBarricaded)
            {
                return $"Boarded-up window · {window.BarricadeFraction:P0}";
            }

            if (window.IsBroken)
            {
                return "Broken window";
            }

            return window.HealthFraction < 1f ? $"Window\nDamaged · {window.HealthFraction:P0}" : "Window";
        }
    }
}
