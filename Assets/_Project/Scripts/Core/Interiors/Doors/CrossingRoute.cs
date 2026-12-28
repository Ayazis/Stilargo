using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>
    /// The shortest walk to a destination through what is shut but passable. A shortest-path search over the two sides of
    /// every such crossing, with the walks between them measured by the caller.
    /// </summary>
    public sealed class CrossingRoute
    {
        private const int Start = 0;
        private const int Goal = 1;
        private const int FirstSide = 2;

        private readonly Func<Vector3, Vector3, float> _walkMetres;

        /// <param name="walkMetres">The length of the walk between two points as things stand; infinity when there is none.</param>
        public CrossingRoute(Func<Vector3, Vector3, float> walkMetres)
        {
            _walkMetres = walkMetres ?? throw new ArgumentNullException(nameof(walkMetres));
        }

        /// <summary>Which crossing comes first on the way, and where to stand for it; false when the way needs none.</summary>
        public bool TryFindFirst((Vector3 From, Vector3 To) walk, IReadOnlyList<Crossing> crossings, out int index, out Vector3 standPoint)
        {
            index = -1;
            standPoint = default;
            if (crossings.Count == 0)
            {
                return false;
            }

            var points = new List<Vector3> { walk.From, walk.To };
            foreach (Crossing crossing in crossings)
            {
                points.Add(crossing.OneSide);
                points.Add(crossing.OtherSide);
            }

            int side = FirstSideReached(points, crossings);
            if (side < FirstSide)
            {
                return false;
            }

            index = CrossingAt(side);
            standPoint = points[side];
            return true;
        }

        // Dijkstra that remembers, for each point, the side where its route first goes through a crossing.
        private int FirstSideReached(IReadOnlyList<Vector3> points, IReadOnlyList<Crossing> crossings)
        {
            var metres = Enumerable.Repeat(float.PositiveInfinity, points.Count).ToArray();
            var firstSide = new int[points.Count];
            var isSettled = new bool[points.Count];
            metres[Start] = 0f;
            int current = Start;
            while (current != Goal)
            {
                isSettled[current] = true;
                for (int next = Goal; next < points.Count; next++)
                {
                    // A walk is never shorter than the straight line, so most need not be measured.
                    bool isCrossing = IsThroughCrossing(current, next);
                    float atLeast = metres[current] + GroundDistance(points[current], points[next]);
                    if (isSettled[next] || !isCrossing && atLeast >= Math.Min(metres[next], metres[Goal]))
                    {
                        continue;
                    }

                    float step = isCrossing ? crossings[CrossingAt(next)].Metres : _walkMetres(points[current], points[next]);
                    float total = metres[current] + step;
                    if (total < metres[next])
                    {
                        metres[next] = total;
                        firstSide[next] = isCrossing && firstSide[current] == Start ? current : firstSide[current];
                    }
                }

                current = NearestUnsettled(metres, isSettled);
                if (current < 0)
                {
                    return Start;
                }
            }

            return firstSide[Goal];
        }

        private static int CrossingAt(int side)
        {
            return (side - FirstSide) / 2;
        }

        private static bool IsThroughCrossing(int from, int to)
        {
            return from >= FirstSide && to >= FirstSide && CrossingAt(from) == CrossingAt(to);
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
