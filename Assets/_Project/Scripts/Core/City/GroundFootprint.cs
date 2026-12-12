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
            if (!TryFind(groundPoints, out Footprint footprint))
            {
                throw new ArgumentException($"No wall line with {MinPointsOnWall} ground points within {WallLineToleranceMetres} m of each other.");
            }

            return footprint;
        }

        /// <summary>
        /// Like <see cref="Find"/>, for models that need not be buildings: false when some side has no wall line (a
        /// tree or a lamp post has none) or the lines enclose nothing.
        /// </summary>
        public static bool TryFind(IReadOnlyCollection<(float X, float Z)> groundPoints, out Footprint footprint)
        {
            if (groundPoints == null)
            {
                throw new ArgumentNullException(nameof(groundPoints));
            }

            float[] xs = groundPoints.Select(point => point.X).OrderBy(x => x).ToArray();
            float[] zs = groundPoints.Select(point => point.Z).OrderBy(z => z).ToArray();
            float? minX = WallLine(xs, xs);
            float? minZ = WallLine(zs, zs);
            float? maxX = WallLine(xs.Reverse(), xs);
            float? maxZ = WallLine(zs.Reverse(), zs);
            if (minX == null || minZ == null || maxX == null || maxZ == null || !(maxX > minX) || !(maxZ > minZ))
            {
                footprint = default;
                return false;
            }

            footprint = new Footprint(minX.Value, minZ.Value, maxX.Value, maxZ.Value);
            return true;
        }

        // The first value, walking in from the outside, with enough of the points within the tolerance of it; null when
        // no value has.
        private static float? WallLine(IEnumerable<float> fromOutside, IReadOnlyCollection<float> all)
        {
            foreach (float value in fromOutside)
            {
                if (all.Count(other => Math.Abs(other - value) <= WallLineToleranceMetres) >= MinPointsOnWall)
                {
                    return value;
                }
            }

            return null;
        }
    }
}
