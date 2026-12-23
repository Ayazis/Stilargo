using System;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// One soldier at a time peeks past a shut door, silently. The soldier first walks to a spot close in front of
    /// the door and kneels there. The peek lasts while the soldier stays selected, kneeling and still, with free
    /// hands, and the door stays shut.
    /// </summary>
    public sealed class DoorPeeking
    {
        // How near the kneeling spot counts as being on it, once the soldier has stopped walking.
        private const float ArrivedMetres = 0.3f;

        private readonly DoorActions _actions;
        private readonly DoorSettings _settings;
        private readonly VisibilityGrid _fog;
        private ISelectable _peeker;
        private Posture _postureBefore;

        public DoorPeeking(DoorActions actions, DoorSettings settings, VisibilityGrid fog)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
        }

        /// <summary>The door being peeked past, or walked to for it; null otherwise.</summary>
        public Door Door { get; private set; }

        /// <summary>What the peek shows; null while nobody peeks.</summary>
        public PeekView View { get; private set; }

        public bool IsPeeking => View != null;

        public bool CanPeek(ISelectable unit, Door door)
        {
            return door.IsShut && _actions.IsFree(unit);
        }

        /// <summary>Starts peeking, or stops when already peeking past (or walking to) this door.</summary>
        public void Toggle(ISelectable unit, Door door)
        {
            if (Door == door)
            {
                Stop();
                return;
            }

            if (!CanPeek(unit, door))
            {
                return;
            }

            Stop();
            unit.Orders.Stop();
            _peeker = unit;
            Door = door;
            Vector3 spot = KneelingSpot(unit, door);
            if (IsAt(unit, spot))
            {
                Begin();
                return;
            }

            unit.Orders.MoveTo(spot);
        }

        /// <summary>Starts or ends the peek as the soldier arrives or can't go on; call every frame.</summary>
        public void Review(ISelectable selected)
        {
            if (Door == null)
            {
                return;
            }

            if (selected != _peeker || !CanPeek(_peeker, Door))
            {
                Stop();
                return;
            }

            if (IsPeeking)
            {
                if (!IsStillPeeking())
                {
                    Stop();
                }

                return;
            }

            if (_peeker.Orders.IsIdle)
            {
                ArriveOrGiveUp();
            }
        }

        /// <summary>See <see cref="PeekView.Look"/>; does nothing while nobody peeks.</summary>
        public void Look(PeekLook look)
        {
            View?.Look(look);
        }

        private Vector3 KneelingSpot(ISelectable unit, Door door)
        {
            return door.Spot.InFrontOn(unit.Position, _settings.PeekStandOffMetres);
        }

        private bool IsAt(ISelectable unit, Vector3 spot)
        {
            return Vector2.Distance(new Vector2(unit.Position.X, unit.Position.Z), new Vector2(spot.X, spot.Z)) <= ArrivedMetres;
        }

        // The spot may lie where the shut door's NavMesh cut leaves no room, so the walk can end a little short of it.
        private void ArriveOrGiveUp()
        {
            if (_actions.InReach(_peeker, Door))
            {
                Begin();
                return;
            }

            Stop();
        }

        private void Begin()
        {
            _postureBefore = _actions.PostureOf(_peeker);
            _actions.Choose(_peeker, Posture.Crouched);
            _actions.ReachFor(_peeker, Door);
            View = new PeekView(Door, _peeker.Position, _settings);
            _fog.Register(View);
        }

        private bool IsStillPeeking()
        {
            return _peeker.Orders.IsIdle && _actions.InReach(_peeker, Door) && _actions.PostureOf(_peeker) == Posture.Crouched;
        }

        private void Stop()
        {
            if (IsPeeking)
            {
                _fog.Unregister(View);
                View = null;
                RiseAgain();
            }

            Door = null;
            _peeker = null;
        }

        // Only a soldier still kneeling is put back; one who stood up or lay down already chose a posture.
        private void RiseAgain()
        {
            if (_actions.PostureOf(_peeker) == Posture.Crouched)
            {
                _actions.Choose(_peeker, _postureBefore);
            }
        }
    }
}
