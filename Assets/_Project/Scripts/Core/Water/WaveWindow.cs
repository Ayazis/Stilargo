using System;

namespace Stilargo.Core.Water
{
    /// <summary>
    /// Which stretch of a long water is simulated: it follows the view in whole cells and stays within the water. A cell
    /// keeps its place in memory while the window moves (they wrap round), so nothing has to be copied.
    /// </summary>
    public sealed class WaveWindow
    {
        private const int Half = 2;

        private readonly WaveGrid _grid;
        private readonly int _lastStart;

        public WaveWindow(WaveGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _lastStart = grid.IsWindow ? (int)Math.Ceiling(grid.Water.Width / grid.CellMetresAlong) - grid.CellsAlong : 0;
        }

        /// <summary>First simulated cell, counted from the water's west end.</summary>
        public int StartCell { get; private set; }

        /// <summary>The start before the last move; cells that only now came in hold waves from elsewhere.</summary>
        public int PreviousStartCell { get; private set; }

        public void CentreOn(float x)
        {
            PreviousStartCell = StartCell;
            float centreCell = (x - _grid.Water.MinX) / _grid.CellMetresAlong;
            int start = (int)Math.Round(centreCell) - (_grid.CellsAlong / Half);
            StartCell = Math.Clamp(start, 0, _lastStart);
        }
    }
}
