using System;

namespace Stilargo.Core.City.Ground
{
    /// <summary>For every point of a grid, about how far the nearest marked point is, in grid steps.</summary>
    internal static class DistanceField
    {
        private const float Diagonal = 1.4142135f;

        /// <summary>Distances in steps; <see cref="float.MaxValue"/> everywhere when nothing is marked.</summary>
        public static float[] To(Func<int, bool> isMarked, int width, int depth)
        {
            var distance = new float[width * depth];
            for (int index = 0; index < distance.Length; index++)
            {
                distance[index] = isMarked(index) ? 0f : float.MaxValue;
            }

            // Two sweeps, each carrying distances on from the neighbours already done.
            for (int z = 0; z < depth; z++)
            {
                for (int x = 0; x < width; x++)
                {
                    Carry(distance, width, depth, (x, z), -1);
                }
            }

            for (int z = depth - 1; z >= 0; z--)
            {
                for (int x = width - 1; x >= 0; x--)
                {
                    Carry(distance, width, depth, (x, z), 1);
                }
            }

            return distance;
        }

        private static void Carry(float[] distance, int width, int depth, (int X, int Z) at, int back)
        {
            float best = distance[(at.Z * width) + at.X];
            best = Math.Min(best, Beside(at.X + back, at.Z, 1f));
            best = Math.Min(best, Beside(at.X, at.Z + back, 1f));
            best = Math.Min(best, Beside(at.X + back, at.Z + back, Diagonal));
            best = Math.Min(best, Beside(at.X - back, at.Z + back, Diagonal));
            distance[(at.Z * width) + at.X] = best;

            float Beside(int x, int z, float step)
            {
                bool isInside = x >= 0 && x < width && z >= 0 && z < depth;
                float there = isInside ? distance[(z * width) + x] : float.MaxValue;
                return there == float.MaxValue ? there : there + step;
            }
        }
    }
}
