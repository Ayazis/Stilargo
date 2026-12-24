using System;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>Peeking over the sill of a window, also between the planks over it.</summary>
    public sealed class WindowPeek : IPeekPlace
    {
        private readonly HouseWindow _window;

        public WindowPeek(HouseWindow window)
        {
            _window = window ?? throw new ArgumentNullException(nameof(window));
        }

        public int Floor => _window.Floor;

        public Vector3 Centre => _window.Spot.Centre;

        public bool CanPeek => !_window.IsClimbed;

        public float EyeAheadMetres => 0.15f;

        public Vector3 KneelingSpot(Vector3 point, float standOffMetres)
        {
            return _window.Spot.InFrontOn(point, standOffMetres);
        }

        public Vector3 AheadFrom(Vector3 point)
        {
            return _window.Spot.Across * -_window.Spot.SideOf(point);
        }

        public bool IsSeen(Func<Vector3, bool> isVisible)
        {
            return _window.Spot.IsSeen(isVisible);
        }
    }
}
