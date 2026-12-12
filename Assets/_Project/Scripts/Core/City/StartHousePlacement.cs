using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Finds a spot for the start house: alone on a field or meadow, with a margin of open ground around it, as close
    /// to the player's entry as possible so it is on the player's side of the river. Standing apart from the town
    /// keeps it easy to see while the interior work is new.
    /// </summary>
    public sealed class StartHousePlacement
    {
        private readonly int _widthCells;
        private readonly int _depthCells;
        private readonly int _marginCells;

        public StartHousePlacement(int widthCells, int depthCells, int marginCells)
        {
            if (widthCells < 1 || depthCells < 1 || marginCells < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(widthCells), $"Size {widthCells} x {depthCells} with margin {marginCells} is not a valid house spot.");
            }

            _widthCells = widthCells;
            _depthCells = depthCells;
            _marginCells = marginCells;
        }

        /// <summary>Picks the plot; <paramref name="taken"/> plots (such as the showcase house's) are skipped.</summary>
        public StartHouseSite Place(CityLayout layout, GridPosition playerEntry, IReadOnlyCollection<Plot> taken)
        {
            if (layout == null || taken == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : nameof(taken));
            }

            Plot site = layout.Plots
                .Where(plot => (plot.Use == PlotUse.Field || plot.Use == PlotUse.Meadow) && !taken.Contains(plot))
                .Where(plot => plot.Area.Width >= _widthCells + _marginCells + _marginCells && plot.Area.Height >= _depthCells + _marginCells + _marginCells)
                .OrderBy(plot => DistanceSquared(plot.Area, playerEntry))
                .FirstOrDefault();
            if (site == null)
            {
                throw new InvalidOperationException(
                    $"No field or meadow fits a {_widthCells} x {_depthCells} cell start house with {_marginCells} cells around it; make it smaller in StartHouse.json.");
            }

            return new StartHouseSite(site, CentredIn(site.Area));
        }

        private static double DistanceSquared(GridRect area, GridPosition point)
        {
            double dx = area.Min.X + (area.Width / 2.0) - point.X;
            double dy = area.Min.Y + (area.Height / 2.0) - point.Y;
            return (dx * dx) + (dy * dy);
        }

        private GridRect CentredIn(GridRect area)
        {
            int x = area.Min.X + ((area.Width - _widthCells) / 2);
            int y = area.Min.Y + ((area.Height - _depthCells) / 2);
            return new GridRect(new GridPosition(x, y), _widthCells, _depthCells);
        }
    }
}
