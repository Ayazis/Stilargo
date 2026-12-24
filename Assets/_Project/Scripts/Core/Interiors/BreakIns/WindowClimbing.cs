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

        private readonly DoorActions _actions;
        private readonly WindowSettings _settings;
        private readonly Func<HouseWindow, IWindowPassage> _passageOf;
        private readonly Dictionary<ISelectable, (HouseWindow Window, int OrdersGiven)> _onTheirWay = new Dictionary<ISelectable, (HouseWindow, int)>();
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
            return _actions.IsFree(unit) && !window.IsBarricaded && !window.IsClimbed && _isFit(unit);
        }

        public void Climb(ISelectable unit, HouseWindow window)
        {
            if (!CanClimb(unit, window))
            {
                return;
            }

            _onTheirWay.Remove(unit);
            Vector3 landing = NearLanding(unit, window);
            if (IsAt(unit, landing))
            {
                SetOut(unit, window);
                return;
            }

            unit.Orders.MoveTo(landing);
            _onTheirWay[unit] = (window, unit.Orders.OrdersGiven);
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

                _onTheirWay.Remove(unit);
                HouseWindow window = pair.Value.Window;
                if (!isCancelled && CanClimb(unit, window) && IsAt(unit, NearLanding(unit, window)))
                {
                    SetOut(unit, window);
                }
            }
        }

        private void SetOut(ISelectable unit, HouseWindow window)
        {
            IWindowPassage passage = _passageOf(window);
            Vector3 beyond = passage.Landing(!passage.IsInside(unit.Position));

            // The way has to be open before the order, or the soldier would be sent round through a door.
            int order = unit.Orders.OrdersGiven + 1;
            passage.OpenFor(() => unit.Orders.OrdersGiven == order && !unit.Orders.IsIdle);
            unit.Orders.MoveTo(beyond);
            NoiseMade?.Invoke(window.Spot.Centre, NoiseMetres);
        }

        private Vector3 NearLanding(ISelectable unit, HouseWindow window)
        {
            IWindowPassage passage = _passageOf(window);
            return passage.Landing(passage.IsInside(unit.Position));
        }

        private static bool IsAt(ISelectable unit, Vector3 landing)
        {
            Vector3 away = unit.Position - landing;
            return new Vector2(away.X, away.Z).Length() <= AtLandingMetres;
        }
    }
}
