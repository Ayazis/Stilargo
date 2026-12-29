using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>The ground just outside a plot.</summary>
    internal static class PlotEdge
    {
        /// <summary>The row of cells just outside one side of a rectangle.</summary>
        public static IEnumerable<GridPosition> Outside(GridRect area, Facing side)
        {
            switch (side)
            {
                case Facing.South:
                    return Enumerable.Range(area.Min.X, area.Width).Select(x => new GridPosition(x, area.Min.Y - 1));
                case Facing.North:
                    return Enumerable.Range(area.Min.X, area.Width).Select(x => new GridPosition(x, area.YMax));
                case Facing.West:
                    return Enumerable.Range(area.Min.Y, area.Height).Select(y => new GridPosition(area.Min.X - 1, y));
                default:
                    return Enumerable.Range(area.Min.Y, area.Height).Select(y => new GridPosition(area.XMax, y));
            }
        }
    }
}
