using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The shortest walk to a destination for someone who can open doors: shut, unbarricaded doors count as ways through,
    /// and so does whatever else the caller adds.
    /// </summary>
    public sealed class DoorRoute
    {
        private static readonly IReadOnlyList<IWayThrough> NoOtherWays = Array.Empty<IWayThrough>();

        private readonly HouseDoors _doors;
        private readonly CrossingRoute _route;

        /// <param name="walkMetres">The length of the walk between two points as things stand; infinity when there is none.</param>
        public DoorRoute(HouseDoors doors, Func<Vector3, Vector3, float> walkMetres)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _route = new CrossingRoute(walkMetres);
        }

        /// <summary>The first door to open on the way, and where to stand to open it; false when no door is in the way.</summary>
        public bool TryFindFirstDoor(Vector3 from, Vector3 to, float standOffMetres, out Door door, out Vector3 standPoint)
        {
            return TryFindFirst((from, to), standOffMetres, NoOtherWays, out door, out _, out standPoint);
        }

        /// <summary>What comes first on the way, a door or one of <paramref name="others"/>; the one that doesn't is null.</summary>
        public bool TryFindFirst(
            (Vector3 From, Vector3 To) walk, float standOffMetres, IReadOnlyList<IWayThrough> others, out Door door, out IWayThrough other, out Vector3 standPoint)
        {
            door = null;
            other = null;
            List<Door> shut = _doors.All.Where(candidate => candidate.CanOpen).ToList();
            List<Crossing> crossings = shut.Select(candidate => Through(candidate, standOffMetres)).Concat(others.Select(way => way.Crossing)).ToList();
            if (!_route.TryFindFirst(walk, crossings, out int index, out standPoint))
            {
                return false;
            }

            if (index < shut.Count)
            {
                door = shut[index];
            }
            else
            {
                other = others[index - shut.Count];
            }

            return true;
        }

        private static Crossing Through(Door door, float standOffMetres)
        {
            Vector3 standOff = door.Spot.Across * standOffMetres;
            return new Crossing(door.Spot.Centre + standOff, door.Spot.Centre - standOff, 2f * standOffMetres);
        }
    }
}
