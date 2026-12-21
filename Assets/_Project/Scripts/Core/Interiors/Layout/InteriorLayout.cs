using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// A walkable building interior on a fine layout grid, floor by floor. Cell (0, 0) is the house's south-west
    /// corner; X runs east and Y north, like the city grid. The match starts in <see cref="StartRoom"/>, by the front door.
    /// </summary>
    public sealed class InteriorLayout
    {
        // The front door swings through the first cell inside it, so characters start a little further in.
        private const double StartInsetCells = 2.0;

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

        /// <summary>The ground-floor room the match starts in: the hall the front door opens into.</summary>
        public LayoutRoom StartRoom { get; }

        public int WidthCells => Ground.Footprint.Width;

        public int DepthCells => Ground.Footprint.Height;

        /// <summary>Free cells of the start room, nearest the front door first, for placing the starting characters.</summary>
        public IReadOnlyList<GridPosition> StartCells()
        {
            double doorX = Entrance.Line.Start.X + (Entrance.Line.Length / 2.0);
            double doorY = Entrance.Line.Start.Y + StartInsetCells;
            return Ground.FreeCells(StartRoom)
                .OrderBy(cell => Math.Pow(cell.X + 0.5 - doorX, 2) + Math.Pow(cell.Y + 0.5 - doorY, 2))
                .ToList();
        }
    }
}
