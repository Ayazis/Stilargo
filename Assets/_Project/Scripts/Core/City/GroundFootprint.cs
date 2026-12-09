using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Finds a building's <see cref="Footprint"/> from the points of its model at ground level. On each side the wall is
    /// the outermost line that many points share (the plinth's face), so a doorstep, a drainpipe or a chipped stone
    /// sticking out further doesn't move it.
    /// </summary>
    public static class GroundFootprint
    {
        /// <summary>How many ground points must lie on a line for it to count as a wall.</summary>
        public const int MinPointsOnWall = 15;

        /// <summary>How far (metres) points may scatter about a wall line and still be on it (stones sit a little off true).</summary>
        public const float WallLineToleranceMetres = 0.03f;

        public static Footprint Find(IReadOnlyCollection<(float X, float Z)> groundPoints)
        {
            if (groundPoints == null)
            {
                throw new ArgumentNullException(nameof(groundPoints));
            }

            float[] xs = groundPoints.Select(point => point.X).OrderBy(x => x).ToArray();
            float[] zs = groundPoints.Select(point => point.Z).OrderBy(z => z).ToArray();
            return new Footprint(WallLine(xs, xs), WallLine(zs, zs), WallLine(xs.Reverse(), xs), WallLine(zs.Reverse(), zs));
        }

        // The first value, walking in from the outside, with enough of the points within the tolerance of it.
        private static float WallLine(IEnumerable<float> fromOutside, IReadOnlyCollection<float> all)
        {
            foreach (float value in fromOutside)
            {
                if (all.Count(other => Math.Abs(other - value) <= WallLineToleranceMetres) >= MinPointsOnWall)
                {
                    return value;
                }
            }

            throw new ArgumentException($"No wall line with {MinPointsOnWall} ground points within {WallLineToleranceMetres} m of each other.");
        }
    }
}
