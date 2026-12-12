using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Which cells of a floor someone can walk to from a starting cell, stepping between neighbours.</summary>
    public static class FloorReach
    {
        private static readonly (int X, int Y)[] Steps = { (1, 0), (-1, 0), (0, 1), (0, -1) };

        /// <summary>Walking distance in cells from <paramref name="start"/> to every reachable cell.</summary>
        public static Dictionary<GridPosition, int> From(FloorLayout floor, GridPosition start)
        {
            if (floor == null)
            {
                throw new ArgumentNullException(nameof(floor));
            }

            var distances = new Dictionary<GridPosition, int>();
            if (floor.IsBlocked(start))
            {
                return distances;
            }

            var queue = new Queue<GridPosition>();
            distances[start] = 0;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                GridPosition cell = queue.Dequeue();
                foreach ((int x, int y) in Steps)
                {
                    var next = new GridPosition(cell.X + x, cell.Y + y);
                    if (!distances.ContainsKey(next) && floor.CanStep(cell, next))
                    {
                        distances[next] = distances[cell] + 1;
                        queue.Enqueue(next);
                    }
                }
            }

            return distances;
        }

        /// <summary>True when every free cell of the floor can be reached from <paramref name="start"/>.</summary>
        public static bool IsAllReachable(FloorLayout floor, GridPosition start)
        {
            Dictionary<GridPosition, int> reached = From(floor, start);
            return floor.Footprint.Cells().Where(cell => !floor.IsBlocked(cell)).All(reached.ContainsKey);
        }
    }
}
