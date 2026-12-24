using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Finds a spot for a walkable house: alone on a field or meadow, with a margin of open ground around it, as close
    /// to a given point as possible. The start house stands near the player's entry, so it is on the player's side of the
    /// river. Standing apart from the town keeps a house easy to see while the interior work is new.
    /// </summary>
    public sealed class StartHousePlacement
    {
        private readonly int _widthCells;
        private readonly int _depthCells;
        private readonly int _marginCells;
        private float _minDistanceCells;
        private Func<GridRect, bool> _isAllowed = area => true;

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

        /// <summary>Skips plots whose middle is closer than this to the point the house is placed near.</summary>
        public StartHousePlacement AtLeastAway(float cells)
        {
            if (!(cells >= 0f) || float.IsInfinity(cells))
            {
                throw new ArgumentOutOfRangeException(nameof(cells), cells, "Must be zero or more.");
            }

            _minDistanceCells = cells;
            return this;
        }

        /// <summary>Only considers plots this lets through, such as those that can be reached on foot.</summary>
        public StartHousePlacement OnlyWhere(Func<GridRect, bool> isAllowed)
        {
            _isAllowed = isAllowed ?? throw new ArgumentNullException(nameof(isAllowed));
            return this;
        }

        /// <summary>Picks the plot nearest <paramref name="near"/>; <paramref name="taken"/> plots (such as the showcase house's) are skipped.</summary>
        public StartHouseSite Place(CityLayout layout, GridPosition near, IReadOnlyCollection<Plot> taken)
        {
            if (layout == null || taken == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : nameof(taken));
            }

            Plot site = layout.Plots
                .Where(plot => (plot.Use == PlotUse.Field || plot.Use == PlotUse.Meadow) && !taken.Contains(plot))
                .Where(plot => plot.Area.Width >= _widthCells + _marginCells + _marginCells && plot.Area.Height >= _depthCells + _marginCells + _marginCells)
                .Where(plot => _isAllowed(plot.Area) && DistanceSquared(plot.Area, near) >= _minDistanceCells * _minDistanceCells)
                .OrderBy(plot => DistanceSquared(plot.Area, near))
                .FirstOrDefault();
            if (site == null)
            {
                throw new InvalidOperationException(
                    $"No field or meadow at least {_minDistanceCells:0} cells away fits a {_widthCells} x {_depthCells} cell house with {_marginCells} cells around it; make it smaller (StartHouse.json, or Pharmacy.json for the pharmacy) or let it stand closer.");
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
