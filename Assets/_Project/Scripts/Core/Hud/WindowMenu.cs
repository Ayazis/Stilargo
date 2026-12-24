using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Hud
{
    /// <summary>What the one selected soldier can do with a window: board it up from inside, climb through and peek past.</summary>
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

        private ISelectable Selected => _selection.Selected.Count == 1 ? _selection.Selected[0] : null;

        public bool CanClimb(HouseWindow window)
        {
            return Selected != null && _climbing.CanClimb(Selected, window);
        }

        public void Climb(HouseWindow window)
        {
            if (CanClimb(window))
            {
                _climbing.Climb(Selected, window);
            }
        }

        public bool CanBoard(HouseWindow window)
        {
            return IsInside(window) && _barricades.CanWorkOn(window);
        }

        public void Board(HouseWindow window)
        {
            if (CanBoard(window))
            {
                _barricades.WorkOn(window);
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
            if (IsInside(window))
            {
                return _barricades.TextFor(window, BoardInvitation, BoardObstacle);
            }

            return window.IsBarricaded ? "Boarded up from inside" : string.Empty;
        }

        private string ClimbText(HouseWindow window)
        {
            if (CanClimb(window))
            {
                return $"Climb {(IsInside(window) ? "out" : "in")}\nNoise · {ClimbNoiseMetres:0.#} m";
            }

            bool isTooHurt = Selected != null && !window.IsBarricaded && !_climbing.IsFit(Selected);
            return isTooHurt ? "You are too hurt to climb" : string.Empty;
        }

        private bool IsInside(HouseWindow window)
        {
            return Selected != null && _climbing.IsInside(Selected, window);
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
