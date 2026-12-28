using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// Soldiers climbing in and out through windows. Told to climb one out of reach, the soldier first walks up to it on
    /// the side they are on; any other order cancels that. Planks keep soldiers out as well as mutants.
    /// </summary>
    public sealed class WindowClimbing
    {
        // Close enough to the landing to climb from where the soldier stopped walking.
        private const float AtLandingMetres = 0.6f;

        // Several who go through one window can't all stand on its landing.
        private const float NearLandingMetres = 1.3f;

        // Covers a pivot about a metre above the floor, but not the floor above.
        private const float SameFloorMetres = 2f;

        private readonly DoorActions _actions;
        private readonly WindowSettings _settings;
        private readonly Func<HouseWindow, IWindowPassage> _passageOf;
        private readonly Dictionary<ISelectable, (HouseWindow Window, int OrdersGiven)> _onTheirWay = new Dictionary<ISelectable, (HouseWindow, int)>();
        private readonly Dictionary<ISelectable, (HouseWindow Window, bool IsGoingOut, int OrdersGiven)> _goingThrough =
            new Dictionary<ISelectable, (HouseWindow, bool, int)>();
        private Func<ISelectable, bool> _isFit = unit => true;

        /// <param name="actions">Knows which soldiers have their hands free.</param>
        public WindowClimbing(DoorActions actions, WindowSettings settings, Func<HouseWindow, IWindowPassage> passageOf)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _passageOf = passageOf ?? throw new ArgumentNullException(nameof(passageOf));
        }

        /// <summary>Where a climb made a sound, and how far it carries.</summary>
        public event Action<Vector3, float> NoiseMade;

        public float NoiseMetres => _settings.ClimbNoiseMetres;

        /// <summary>Who is well enough to climb; everybody without this.</summary>
        public WindowClimbing WithFitnessCheck(Func<ISelectable, bool> isFit)
        {
            _isFit = isFit ?? throw new ArgumentNullException(nameof(isFit));
            return this;
        }

        public bool IsFit(ISelectable unit)
        {
            return _isFit(unit);
        }

        public bool IsInside(ISelectable unit, HouseWindow window)
        {
            return _passageOf(window).IsInside(unit.Position);
        }

        public bool CanClimb(ISelectable unit, HouseWindow window)
        {
            return IsPassableFor(unit, window) && !window.IsClimbed;
        }

        /// <summary>True when the soldier can climb it now, or as soon as whoever is climbing it is through.</summary>
        public bool IsPassableFor(ISelectable unit, HouseWindow window)
        {
            return _actions.IsFree(unit) && !window.IsBarricaded && _isFit(unit);
        }

        /// <summary>The climb as part of a longer walk.</summary>
        public Crossing CrossingOf(HouseWindow window)
        {
            IWindowPassage passage = _passageOf(window);
            Vector3 inside = passage.Landing(true);
            Vector3 outside = passage.Landing(false);
            return new Crossing(inside, outside, Vector3.Distance(inside, outside) + _settings.SoldierDetourMetres);
        }

        /// <summary>Opens the way for a soldier who is walking on to somewhere beyond the window; false while they aren't at it.</summary>
        public bool TryPassThrough(ISelectable unit, HouseWindow window)
        {
            IWindowPassage passage = _passageOf(window);
            bool isGoingOut = passage.IsInside(unit.Position);
            Vector3 landing = passage.Landing(isGoingOut);
            bool isThere = IsWithin(unit, landing, NearLandingMetres) && Math.Abs(unit.Position.Y - landing.Y) <= SameFloorMetres;
            if (!isThere || !IsPassableFor(unit, window))
            {
                return false;
            }

            _goingThrough[unit] = (window, isGoingOut, unit.Orders.OrdersGiven);
            passage.OpenFor(() => IsGoingThrough(unit));
            NoiseMade?.Invoke(window.Spot.Centre, NoiseMetres);
            return true;
        }

        public void Climb(ISelectable unit, HouseWindow window)
        {
            if (!CanClimb(unit, window))
            {
                return;
            }

            _onTheirWay.Remove(unit);
            Vector3 landing = NearLanding(unit, window);
            if (IsWithin(unit, landing, AtLandingMetres))
            {
                SetOut(unit, window);
                return;
            }

            unit.Orders.MoveTo(landing);
            _onTheirWay[unit] = (window, unit.Orders.OrdersGiven);
        }

        /// <summary>True while a window stands open for this soldier: from the order until they are on the other side.</summary>
        public bool IsGoingThrough(ISelectable unit)
        {
            return _goingThrough.TryGetValue(unit, out (HouseWindow Window, bool IsGoingOut, int OrdersGiven) climb)
                && unit.Orders.OrdersGiven == climb.OrdersGiven && !unit.Orders.IsIdle
                && _passageOf(climb.Window).IsInside(unit.Position) == climb.IsGoingOut;
        }

        /// <summary>Where the soldier comes down behind the window that stands open for them; false when none does.</summary>
        public bool TryFindFarLanding(ISelectable unit, out Vector3 landing)
        {
            bool isGoingThrough = IsGoingThrough(unit);
            landing = isGoingThrough ? _passageOf(_goingThrough[unit].Window).Landing(!_goingThrough[unit].IsGoingOut) : default;
            return isGoingThrough;
        }

        /// <summary>Lets soldiers who reached their window climb; call every frame.</summary>
        public void Tick()
        {
            foreach (KeyValuePair<ISelectable, (HouseWindow Window, int OrdersGiven)> pair in _onTheirWay.ToList())
            {
                ISelectable unit = pair.Key;
                bool isCancelled = unit.Orders.OrdersGiven != pair.Value.OrdersGiven;
                if (!isCancelled && !unit.Orders.IsIdle)
                {
                    continue;
                }

                HouseWindow window = pair.Value.Window;
                if (!isCancelled && window.IsClimbed && IsPassableFor(unit, window))
                {
                    // Waits for whoever is on the sill.
                    continue;
                }

                _onTheirWay.Remove(unit);
                if (!isCancelled && CanClimb(unit, window) && IsWithin(unit, NearLanding(unit, window), NearLandingMetres))
                {
                    SetOut(unit, window);
                }
            }
        }

        private void SetOut(ISelectable unit, HouseWindow window)
        {
            IWindowPassage passage = _passageOf(window);
            bool isGoingOut = passage.IsInside(unit.Position);

            // The way has to be open before the order, or the soldier would be sent round through a door.
            _goingThrough[unit] = (window, isGoingOut, unit.Orders.OrdersGiven + 1);
            passage.OpenFor(() => IsGoingThrough(unit));
            unit.Orders.MoveTo(passage.Landing(!isGoingOut));
            NoiseMade?.Invoke(window.Spot.Centre, NoiseMetres);
        }

        private Vector3 NearLanding(ISelectable unit, HouseWindow window)
        {
            IWindowPassage passage = _passageOf(window);
            return passage.Landing(passage.IsInside(unit.Position));
        }

        private static bool IsWithin(ISelectable unit, Vector3 landing, float metres)
        {
            Vector3 away = unit.Position - landing;
            return new Vector2(away.X, away.Z).Length() <= metres;
        }
    }
}
