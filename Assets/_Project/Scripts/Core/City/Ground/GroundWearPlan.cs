using System;

namespace Stilargo.Core.City.Ground
{
    /// <summary>The wear and relief of the whole map's ground on a regular grid of points, from the south-west corner.</summary>
    public sealed class GroundWearPlan
    {
        private readonly GroundWear[] _wear;
        private readonly float[] _heights;

        internal GroundWearPlan((int Width, int Depth) size, float stepMetres, GroundWear[] wear, float[] heights)
        {
            Width = size.Width;
            Depth = size.Depth;
            StepMetres = stepMetres;
            _wear = wear ?? throw new ArgumentNullException(nameof(wear));
            _heights = heights ?? throw new ArgumentNullException(nameof(heights));
        }

        /// <summary>Points from west to east.</summary>
        public int Width { get; }

        /// <summary>Points from south to north.</summary>
        public int Depth { get; }

        public float StepMetres { get; }

        public GroundWear At(int x, int z)
        {
            return _wear[(z * Width) + x];
        }

        public GroundWear Nearest(float eastMetres, float northMetres)
        {
            return At(IndexOf(eastMetres, Width), IndexOf(northMetres, Depth));
        }

        /// <summary>Height above the flat ground people walk on, never below it.</summary>
        public float HeightAt(float eastMetres, float northMetres)
        {
            return _heights[(IndexOf(northMetres, Depth) * Width) + IndexOf(eastMetres, Width)];
        }

        private int IndexOf(float metres, int count)
        {
            return Math.Max(0, Math.Min(count - 1, (int)(metres / StepMetres)));
        }
    }
}
