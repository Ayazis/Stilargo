using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// A walkable building interior on a fine layout grid, floor by floor. Cell (0, 0) is the house's south-west
    /// corner; X runs east and Y north, like the city grid. The match starts in <see cref="StartRoom"/>.
    /// </summary>
    public sealed class InteriorLayout
    {
        public InteriorLayout(IReadOnlyList<FloorLayout> floors, WallPiece entrance, LayoutRoom startRoom)
        {
            if (floors == null || floors.Count == 0 || floors.Any(floor => floor == null))
            {
                throw new ArgumentException("A layout has at least one floor and no null floors.", nameof(floors));
            }

            Floors = floors.ToList();
            Entrance = entrance ?? throw new ArgumentNullException(nameof(entrance));
            StartRoom = startRoom ?? throw new ArgumentNullException(nameof(startRoom));
            if (!Floors[0].Rooms.Contains(startRoom))
            {
                throw new ArgumentException("The start room must be on the ground floor.", nameof(startRoom));
            }
        }

        public IReadOnlyList<FloorLayout> Floors { get; }

        public FloorLayout Ground => Floors[0];

        /// <summary>The front door on the ground floor's outer wall.</summary>
        public WallPiece Entrance { get; }

        /// <summary>The ground-floor room the match starts in.</summary>
        public LayoutRoom StartRoom { get; }

        public int WidthCells => Ground.Footprint.Width;

        public int DepthCells => Ground.Footprint.Height;

        /// <summary>Free cells of the start room, nearest its middle first, for placing the starting characters.</summary>
        public IReadOnlyList<GridPosition> StartCells()
        {
            GridRect area = StartRoom.Area;
            double middleX = area.Min.X + (area.Width / 2.0);
            double middleY = area.Min.Y + (area.Height / 2.0);
            return area.Cells()
                .Where(cell => !Ground.IsBlocked(cell))
                .OrderBy(cell => Math.Pow(cell.X + 0.5 - middleX, 2) + Math.Pow(cell.Y + 0.5 - middleY, 2))
                .ToList();
        }
    }
}
