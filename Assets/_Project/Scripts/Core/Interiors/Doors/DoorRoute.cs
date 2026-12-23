using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The shortest walk to a destination for someone who can open doors: shut, unbarricaded doors count as ways
    /// through. A shortest-path search over the two faces of every such door, with the walks between them measured
    /// by the caller.
    /// </summary>
    public sealed class DoorRoute
    {
        private const int Start = 0;
        private const int Goal = 1;
        private const int FirstFace = 2;

        private readonly HouseDoors _doors;
        private readonly Func<Vector3, Vector3, float> _walkMetres;

        /// <param name="walkMetres">The length of the walk between two points as things stand; infinity when there is none.</param>
        public DoorRoute(HouseDoors doors, Func<Vector3, Vector3, float> walkMetres)
        {
            _doors = doors ?? throw new ArgumentNullException(nameof(doors));
            _walkMetres = walkMetres ?? throw new ArgumentNullException(nameof(walkMetres));
        }

        /// <summary>The first door to open on the way, and where to stand to open it; false when no door is in the way.</summary>
        public bool TryFindFirstDoor(Vector3 from, Vector3 to, float standOffMetres, out Door door, out Vector3 standPoint)
        {
            door = null;
            standPoint = default;
            List<Door> shut = _doors.All.Where(candidate => candidate.CanOpen).ToList();
            if (shut.Count == 0)
            {
                return false;
            }

            var points = new List<Vector3> { from, to };
            foreach (Door candidate in shut)
            {
                points.Add(candidate.Spot.Centre + (candidate.Spot.Across * standOffMetres));
                points.Add(candidate.Spot.Centre - (candidate.Spot.Across * standOffMetres));
            }

            int face = FirstFaceCrossed(points);
            if (face < FirstFace)
            {
                return false;
            }

            door = shut[(face - FirstFace) / 2];
            standPoint = points[face];
            return true;
        }

        // Dijkstra that remembers, for each point, the face where its route first goes through a door.
        private int FirstFaceCrossed(IReadOnlyList<Vector3> points)
        {
            var metres = Enumerable.Repeat(float.PositiveInfinity, points.Count).ToArray();
            var firstFace = new int[points.Count];
            var isSettled = new bool[points.Count];
            metres[Start] = 0f;
            int current = Start;
            while (current != Goal)
            {
                isSettled[current] = true;
                for (int next = Goal; next < points.Count; next++)
                {
                    // A walk is never shorter than the straight line, so most need not be measured.
                    float atLeast = metres[current] + GroundDistance(points[current], points[next]);
                    if (isSettled[next] || !IsThroughDoor(current, next) && atLeast >= Math.Min(metres[next], metres[Goal]))
                    {
                        continue;
                    }

                    bool isCrossing = IsThroughDoor(current, next);
                    float total = isCrossing ? atLeast : metres[current] + _walkMetres(points[current], points[next]);
                    if (total < metres[next])
                    {
                        metres[next] = total;
                        firstFace[next] = isCrossing && firstFace[current] == Start ? current : firstFace[current];
                    }
                }

                current = NearestUnsettled(metres, isSettled);
                if (current < 0)
                {
                    return Start;
                }
            }

            return firstFace[Goal];
        }

        private static bool IsThroughDoor(int from, int to)
        {
            return from >= FirstFace && to >= FirstFace && (from - FirstFace) / 2 == (to - FirstFace) / 2;
        }

        private static int NearestUnsettled(IReadOnlyList<float> metres, IReadOnlyList<bool> isSettled)
        {
            int nearest = -1;
            float best = float.PositiveInfinity;
            for (int index = 0; index < metres.Count; index++)
            {
                if (!isSettled[index] && metres[index] < best)
                {
                    nearest = index;
                    best = metres[index];
                }
            }

            return nearest;
        }

        private static float GroundDistance(Vector3 from, Vector3 to)
        {
            return Vector2.Distance(new Vector2(from.X, from.Z), new Vector2(to.X, to.Z));
        }
    }
}
