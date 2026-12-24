using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.Interiors.Doors;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>
    /// Where one mutant goes when its goal is in a house it can't get into: the nearest way in, where a crowd counts as
    /// extra metres, and so do planks once it stands before them. One that besieges a house also finds its way through
    /// the shut doors inside. Bashing is up to its bashers.
    /// </summary>
    public sealed class BreakIn
    {
        private const float ReviewIntervalSeconds = 0.5f;

        // Clear of the wall and of what a shut door cuts out of the NavMesh, and well within bashing reach.
        private const float StandOffMetres = 1f;

        // It has to stand before a way in to notice the planks on it.
        private const float NoticePlanksMetres = 2f;

        private readonly WaysIn _ways;
        private readonly Func<InteriorLayout, IEnumerable<IWayIn>> _usableWaysInto;
        private readonly WindowSettings _settings;
        private readonly HashSet<IWayIn> _knownBoarded = new HashSet<IWayIn>();
        private Func<Vector3, Vector3, float> _walkMetres = (from, to) => float.PositiveInfinity;
        private DoorRoute _insideRoute;
        private float _secondsToReview;

        /// <param name="ways">Shared by all mutants, so they see how busy each way in is.</param>
        /// <param name="usableWaysInto">The ways into a house this mutant can use.</param>
        public BreakIn(WaysIn ways, Func<InteriorLayout, IEnumerable<IWayIn>> usableWaysInto, WindowSettings settings)
        {
            _ways = ways ?? throw new ArgumentNullException(nameof(ways));
            _usableWaysInto = usableWaysInto ?? throw new ArgumentNullException(nameof(usableWaysInto));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>What it is after now: something shut, or an opening to go through; null when nothing is in its way.</summary>
        public IWayIn Target { get; private set; }

        /// <summary>Where to walk for <see cref="Target"/>: in front of it, or just past it once it is open.</summary>
        public Vector3 Destination { get; private set; }

        /// <param name="walkMetres">How long this mutant's walk between two points is as things stand; infinity when there is none.</param>
        public BreakIn Walking(HouseDoors doors, Func<Vector3, Vector3, float> walkMetres)
        {
            _walkMetres = walkMetres ?? throw new ArgumentNullException(nameof(walkMetres));
            _insideRoute = new DoorRoute(doors, walkMetres);
            return this;
        }

        /// <summary>Thinks again a few times a second; true when it just did, or stopped caring.</summary>
        public bool Tick(BasherState state, float seconds)
        {
            if (!state.IsHunting)
            {
                bool wasBusy = Target != null;
                GiveUp();
                return wasBusy;
            }

            _secondsToReview -= seconds;
            if (_secondsToReview > 0f)
            {
                return false;
            }

            _secondsToReview = ReviewIntervalSeconds;
            Review(state);
            return true;
        }

        /// <summary>Thinks again on the next tick, e.g. because something gave.</summary>
        public void Reconsider()
        {
            _secondsToReview = 0f;
        }

        public void GiveUp()
        {
            Take(null);
        }

        private void Review(BasherState state)
        {
            InteriorLayout house = _ways.HouseAt(state.Goal);
            if (house == null || !float.IsPositiveInfinity(_walkMetres(state.Position, state.Goal)))
            {
                GiveUp();
            }
            else if (_ways.HouseAt(state.Position) == house)
            {
                HeadForInsideDoor(state);
            }
            else
            {
                HeadForWayIn(house, state.Position);
            }
        }

        private void HeadForInsideDoor(BasherState state)
        {
            // Finding the way through a house costs many walks, so it sticks to a door until that gives.
            if (Target is Door current && !current.IsOutside && current.IsShut)
            {
                return;
            }

            if (state.IsBesieging && _insideRoute.TryFindFirstDoor(state.Position, state.Goal, StandOffMetres, out Door door, out Vector3 standPoint))
            {
                Take(door);
                Destination = standPoint;
                return;
            }

            GiveUp();
        }

        private void HeadForWayIn(InteriorLayout house, Vector3 position)
        {
            List<IWayIn> ways = _usableWaysInto(house).Where(way => !way.IsImpenetrable).ToList();
            _knownBoarded.UnionWith(ways.Where(way => way.IsBarricaded && way.Spot.GroundDistanceTo(position) <= NoticePlanksMetres));
            Take(Nearest(ways, position));
            if (Target != null)
            {
                Destination = Target.KeepsMutantsOut ? OutsideOf(Target) : Target.Spot.Centre - (Target.Spot.Across * StandOffMetres);
            }
        }

        private IWayIn Nearest(IEnumerable<IWayIn> ways, Vector3 position)
        {
            IWayIn nearest = null;
            float best = float.PositiveInfinity;
            foreach (IWayIn way in ways.OrderBy(way => way.Spot.GroundDistanceTo(position)))
            {
                // A walk is never shorter than the straight line, so most need not be measured.
                float extra = ExtraMetres(way);
                if (way.Spot.GroundDistanceTo(position) - StandOffMetres + extra >= best)
                {
                    continue;
                }

                float metres = _walkMetres(position, OutsideOf(way)) + extra;
                if (metres < best)
                {
                    nearest = way;
                    best = metres;
                }
            }

            return nearest;
        }

        private float ExtraMetres(IWayIn way)
        {
            if (!way.KeepsMutantsOut)
            {
                return 0f;
            }

            int others = _ways.CrowdAt(way) - (way == Target ? 1 : 0);
            float forPlanks = way.IsBarricaded && _knownBoarded.Contains(way) ? _settings.BoardedDetourMetres : 0f;
            return (others * _settings.CrowdDetourMetres) + forPlanks;
        }

        private static Vector3 OutsideOf(IWayIn way)
        {
            return way.Spot.Centre + (way.Spot.Across * StandOffMetres);
        }

        private void Take(IWayIn way)
        {
            if (way == Target)
            {
                return;
            }

            if (Target != null)
            {
                _ways.Leave(Target);
            }

            Target = way;
            if (way != null)
            {
                _ways.Join(way);
            }
        }
    }
}
