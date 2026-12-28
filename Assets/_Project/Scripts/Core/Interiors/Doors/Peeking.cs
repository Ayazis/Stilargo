using System;
using System.Numerics;
using Stilargo.Core.Combat;
using Stilargo.Core.Fog;
using Stilargo.Core.Selection;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// One soldier at a time peeks past a door, a window or a corner, silently. The soldier first walks to a spot close
    /// to it and kneels there. The peek lasts while the soldier stays selected, kneeling and still, with free hands, and
    /// the place can still be peeked past.
    /// </summary>
    public sealed class Peeking
    {
        // How near the kneeling spot counts as being on it, once the soldier has stopped walking.
        private const float ArrivedMetres = 0.3f;

        private readonly DoorActions _actions;
        private readonly DoorSettings _settings;
        private readonly VisibilityGrid _fog;
        private ISelectable _peeker;
        private Posture _postureBefore;

        public Peeking(DoorActions actions, DoorSettings settings, VisibilityGrid fog)
        {
            _actions = actions ?? throw new ArgumentNullException(nameof(actions));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _fog = fog ?? throw new ArgumentNullException(nameof(fog));
        }

        public DoorSettings Settings => _settings;

        /// <summary>What is being peeked past, or walked to for it; null otherwise.</summary>
        public IPeekPlace Place { get; private set; }

        /// <summary>What the peek shows; null while nobody peeks.</summary>
        public PeekView View { get; private set; }

        public bool IsPeeking => View != null;

        /// <summary>Who is peeking; null while nobody peeks.</summary>
        public ISelectable Peeker => IsPeeking ? _peeker : null;

        /// <summary>Who is peeking, or walking up to do so; null otherwise.</summary>
        public ISelectable Soldier => _peeker;

        public bool CanPeek(ISelectable unit, IPeekPlace place)
        {
            return place.CanPeek && _actions.IsFree(unit);
        }

        public bool IsInReach(ISelectable unit, IPeekPlace place)
        {
            return GroundDistance(unit.Position, place.Centre) <= _settings.UseReachMetres;
        }

        /// <summary>Starts peeking, or stops when already peeking past (or walking to) this place.</summary>
        public void Toggle(ISelectable unit, IPeekPlace place)
        {
            if (Place == place)
            {
                Stop();
                return;
            }

            if (!CanPeek(unit, place))
            {
                return;
            }

            Stop();
            unit.Orders.Stop();
            _peeker = unit;
            Place = place;
            Vector3 spot = place.KneelingSpot(unit.Position, _settings.PeekStandOffMetres);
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
            if (Place == null)
            {
                return;
            }

            if (selected != _peeker || !CanPeek(_peeker, Place))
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

        private static float GroundDistance(Vector3 from, Vector3 to)
        {
            return Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
        }

        private static bool IsAt(ISelectable unit, Vector3 spot)
        {
            return GroundDistance(unit.Position, spot) <= ArrivedMetres;
        }

        // The spot may lie where the shut door's NavMesh cut leaves no room, so the walk can end a little short of it.
        private void ArriveOrGiveUp()
        {
            if (IsInReach(_peeker, Place))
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
            _actions.ReachFor(_peeker, Place.Centre);
            View = new PeekView(Place, _peeker.Position, _settings);
            _fog.Register(View);
        }

        private bool IsStillPeeking()
        {
            return _peeker.Orders.IsIdle && IsInReach(_peeker, Place) && _actions.PostureOf(_peeker) == Posture.Crouched;
        }

        private void Stop()
        {
            if (IsPeeking)
            {
                _fog.Unregister(View);
                View = null;
                RiseAgain();
            }

            Place = null;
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
