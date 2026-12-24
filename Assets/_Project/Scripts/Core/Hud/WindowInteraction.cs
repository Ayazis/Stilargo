using System;
using System.Numerics;
using Stilargo.Core.Interiors.BreakIns;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Core.Hud
{
    /// <summary>
    /// Pointing at a ground-floor window: a left click climbs through, a right click from inside nails planks over it or
    /// tears them down.
    /// </summary>
    public sealed class WindowInteraction : IHouseInteraction, IPeekable
    {
        private readonly WindowMenu _menu;
        private readonly HouseWindow _window;
        private readonly Func<HouseWindow, bool> _isShown;

        /// <param name="isShown">Whether the selected soldier is near enough and the player sees the window.</param>
        public WindowInteraction(WindowMenu menu, WindowPeek peek, HouseWindow window, Func<HouseWindow, bool> isShown)
        {
            _menu = menu ?? throw new ArgumentNullException(nameof(menu));
            PeekPlace = peek ?? throw new ArgumentNullException(nameof(peek));
            _window = window ?? throw new ArgumentNullException(nameof(window));
            _isShown = isShown ?? throw new ArgumentNullException(nameof(isShown));
        }

        public IPeekPlace PeekPlace { get; }

        public bool IsAvailable => _isShown(_window);

        public bool CanClick => _menu.CanClimb(_window);

        public string ClickText => _menu.UseText(_window, PeekPlace);

        public bool CanRightClick => _menu.CanBoard(_window);

        public string DetailText => _menu.BoardText(_window);

        public Vector3 NoiseOrigin => _window.Spot.Centre;

        public float NoiseMetres => CanClick ? _menu.ClimbNoiseMetres : 0f;

        public void Click()
        {
            _menu.Climb(_window);
        }

        public bool TryRightClick()
        {
            // A stray second click must not turn into a move order, which would cancel the work.
            if (_menu.IsBoarding(_window))
            {
                return true;
            }

            if (!CanRightClick)
            {
                return false;
            }

            _menu.Board(_window);
            return true;
        }
    }
}
