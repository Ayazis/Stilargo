using System;
using System.Numerics;
using Stilargo.Core.Fog;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// One soldier at a time peeks past a shut door, silently. It lasts while the soldier stays selected, stands
    /// still at the door with free hands and the door stays shut.
    /// </summary>
    public sealed class DoorPeeking
    {
        private readonly DoorActions _actions;
        private readonly DoorSettings _settings;
        private readonly VisibilityGrid _fog;
        private ISelectable _peeker;

        public DoorPeeking(DoorActions actions, DoorSettings settings, VisibilityGrid fog)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
        }

        /// <summary>The door being peeked past; null while nobody peeks.</summary>
        public Door Door { get; private set; }

        /// <summary>What the peek shows; null while nobody peeks.</summary>
        public PeekView View { get; private set; }

        public bool IsPeeking => View != null;

        public bool CanPeek(ISelectable unit, Door door)
        {
            return door.IsShut && _actions.IsFree(unit);
        }

        /// <summary>Starts peeking, or stops when already peeking past this door. Out of reach, the soldier only walks there.</summary>
        public void Toggle(ISelectable unit, Door door)
        {
            if (IsPeeking && Door == door)
            {
                Stop();
                return;
            }

            if (!CanPeek(unit, door) || _actions.WalkedUp(unit, door))
            {
                return;
            }

            Stop();
            unit.Orders.Stop();
            _actions.ReachFor(unit, door);
            _peeker = unit;
            Door = door;
            View = new PeekView(door, unit.Position, _settings);
            _fog.Register(View);
        }

        /// <summary>Ends the peek once the soldier or the door no longer allows it; call every frame.</summary>
        public void Review(ISelectable selected)
        {
            if (IsPeeking && !IsStillPeeking(selected))
            {
                Stop();
            }
        }

        public void Steer(Vector2 groundDirection, float seconds)
        {
            View?.Steer(groundDirection, seconds);
        }

        private bool IsStillPeeking(ISelectable selected)
        {
            return selected == _peeker && CanPeek(_peeker, Door) && _peeker.Orders.IsIdle && _actions.InReach(_peeker, Door);
        }

        private void Stop()
        {
            if (!IsPeeking)
            {
                return;
            }

            _fog.Unregister(View);
            View = null;
            Door = null;
            _peeker = null;
        }
    }
}
