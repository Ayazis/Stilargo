using System;
using Stilargo.Core.City.Remains;

namespace Stilargo.Core.City.Growth
{
    /// <summary>
    /// One side of a standing house as a grid of small squares, seen from the street: columns run to the right of the way
    /// the wall faces, rows go up from the ground.
    /// </summary>
    public sealed class WallFace
    {
        private readonly WallCell[] _cells;
        private readonly float[] _reachMetres;
        private readonly float _firstColumnMetres;

        /// <param name="middle">On the ground below the model's origin; its yaw is the way the wall faces.</param>
        /// <param name="grid">Metres per square, squares per row, and where the first column starts from the middle.</param>
        /// <param name="cells">Row by row from the ground.</param>
        /// <param name="reachMetres">How far each square lies in front of <paramref name="middle"/>.</param>
        public WallFace(GroundPose middle, (float CellMetres, int Columns, float FirstColumnMetres) grid, WallCell[] cells, float[] reachMetres)
        {
            if (cells == null || reachMetres == null || cells.Length != reachMetres.Length || grid.Columns <= 0 || cells.Length % grid.Columns != 0)
            {
                throw new ArgumentException("A wall face needs whole rows of squares and a reach for each.");
            }

            Middle = middle;
            CellMetres = grid.CellMetres;
            Columns = grid.Columns;
            _firstColumnMetres = grid.FirstColumnMetres;
            _cells = cells;
            _reachMetres = reachMetres;
        }

        public GroundPose Middle { get; }

        public float CellMetres { get; }

        public int Columns { get; }

        public int Rows => _cells.Length / Columns;

        public WallCell At(int column, int row)
        {
            return column < 0 || row < 0 || column >= Columns || row >= Rows ? WallCell.None : _cells[(row * Columns) + column];
        }

        /// <summary>The highest row with wall in a column; -1 without any.</summary>
        public int TopRowOf(int column)
        {
            for (int row = Rows - 1; row >= 0; row--)
            {
                if (At(column, row) != WallCell.None)
                {
                    return row;
                }
            }

            return -1;
        }

        /// <summary>How far the wall itself lies in front of <see cref="Middle"/> between two columns: the most common reach.</summary>
        public float ReachBetween(int firstColumn, int columns, int rows)
        {
            float sum = 0f;
            int count = 0;
            for (int row = 0; row < Math.Min(rows, Rows); row++)
            {
                for (int column = firstColumn; column < firstColumn + columns; column++)
                {
                    if (At(column, row) == WallCell.Wall)
                    {
                        sum += _reachMetres[(row * Columns) + column];
                        count++;
                    }
                }
            }

            return count == 0 ? 0f : sum / count;
        }

        /// <summary>The spot on the ground <paramref name="reachMetres"/> in front of the middle and <paramref name="column"/> squares along.</summary>
        public GroundPose PointAt(float column, float reachMetres)
        {
            float along = _firstColumnMetres + (column * CellMetres);
            float radians = Middle.YawDegrees * MathF.PI / 180f;
            float outX = MathF.Sin(radians);
            float outZ = MathF.Cos(radians);
            return new GroundPose(Middle.X + (outX * reachMetres) + (outZ * along), Middle.Z + (outZ * reachMetres) - (outX * along), Middle.YawDegrees);
        }
    }
}
