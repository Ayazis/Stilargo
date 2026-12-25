using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Water
{
    /// <summary>
    /// The cells a stretch of water is simulated in. Waves are computed as frequencies, which wants powers of two and
    /// takes what leaves one end to come in at the other. Across (z), the banks lie on the outermost cells' edges and
    /// throw waves back. Along (x), short water is laid out twice, the second time mirrored, which does the same for its
    /// ends; long water gets a window that <see cref="WaveWindow"/> slides along it.
    /// </summary>
    public sealed class WaveGrid
    {
        public const int MaxCellsAlong = 2048;
        public const int MaxCellsAcross = 512;
        private const int MinCells = 32;
        private const int MirroredCopies = 2;

        public WaveGrid(GroundRect water, float cellMetres, float windowMetres)
        {
            RequirePositive(cellMetres, nameof(cellMetres));
            RequirePositive(windowMetres, nameof(windowMetres));
            Water = water;
            CellsAcross = CellsFor(water.Depth / cellMetres, MaxCellsAcross);
            CellMetresAcross = water.Depth / CellsAcross;
            IsWindow = water.Width > windowMetres;
            if (IsWindow)
            {
                CellsAlong = CellsFor(windowMetres / cellMetres, MaxCellsAlong);
                CellMetresAlong = windowMetres / CellsAlong;
                return;
            }

            int shown = CellsFor(water.Width / cellMetres, MaxCellsAlong / MirroredCopies);
            CellsAlong = shown * MirroredCopies;
            CellMetresAlong = water.Width / shown;
        }

        public GroundRect Water { get; }

        public int CellsAlong { get; }

        public int CellsAcross { get; }

        public float CellMetresAlong { get; }

        public float CellMetresAcross { get; }

        /// <summary>True when the cells cover only part of the water's length.</summary>
        public bool IsWindow { get; }

        /// <summary>Length after which the cells repeat, along the water.</summary>
        public float LengthMetres => CellsAlong * CellMetresAlong;

        // The smallest power of two that is fine enough, or the largest allowed.
        private static int CellsFor(float wanted, int max)
        {
            int cells = MinCells;
            while (cells < wanted && cells < max)
            {
                cells *= 2;
            }

            return cells;
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }
        }
    }
}
