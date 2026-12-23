using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>
    /// The parts of a floor that solid props must leave free: in front of doors and stairs, where people stand to
    /// search furniture, where the match starts, and where loose finds may lie.
    /// </summary>
    public static class RoomKeepClear
    {
        // The starting characters stand spread over the first cells of the start room.
        private const int StartCellCount = 12;
        private const int StandingRoomCells = 1;
        private const int LooseFindRoomCells = 2;

        /// <summary>Doorways and stairs: nothing at all may lie here, not even litter.</summary>
        public static IReadOnlyList<GridRect> Passages(FloorLayout floor, int passageCells)
        {
            if (floor == null)
            {
                throw new ArgumentNullException(nameof(floor));
            }

            List<GridRect> areas = floor.Walls
                .Where(wall => wall.Kind == WallPieceKind.Door)
                .Select(door => InteriorLayoutPlanner.DoorFront(door, passageCells))
                .ToList();
            areas.AddRange(new[] { floor.StairsUp, floor.StairsDown }.Where(stairs => stairs != null).Select(stairs => BesideStairs(stairs, passageCells)));
            return areas;
        }

        /// <summary>Where a find may lie on the floor of each room.</summary>
        public static IReadOnlyList<GridRect> LooseFinds(FloorLayout floor)
        {
            if (floor == null)
            {
                throw new ArgumentNullException(nameof(floor));
            }

            var areas = new List<GridRect>();
            foreach (LayoutRoom room in floor.Rooms)
            {
                // A bare room keeps its find in the middle; a pile of planks lies on the cell furthest from it.
                List<GridPosition> free = floor.FreeCells(room).ToList();
                areas.Add(Around(free.First(), StandingRoomCells));
                areas.Add(Around(free.Last(), LooseFindRoomCells));
            }

            return areas;
        }

        /// <summary>Spots people walk to; litter may lie here, solid props may not.</summary>
        public static IReadOnlyList<GridRect> StandingSpots(InteriorLayout layout, FloorLayout floor)
        {
            if (layout == null || floor == null)
            {
                throw new ArgumentNullException(layout == null ? nameof(layout) : nameof(floor));
            }

            var areas = new List<GridRect>();
            foreach (LayoutRoom room in floor.Rooms)
            {
                foreach (FurniturePiece piece in floor.Furniture.Where(piece => room.Area.Contains(piece.Area.Min)))
                {
                    areas.Add(Around(FurnitureAccess.Approach(floor, room, piece.Area), StandingRoomCells));
                }

            }

            areas.AddRange(LooseFinds(floor));

            if (floor == layout.Ground)
            {
                areas.AddRange(layout.StartCells().Take(StartCellCount).Select(cell => Around(cell, StandingRoomCells)));
            }

            return areas;
        }

        private static GridRect BesideStairs(StairFlight stairs, int passageCells)
        {
            GridRect clearance = stairs.Clearance;
            return new GridRect(new GridPosition(clearance.Min.X, clearance.Min.Y - passageCells), clearance.Width, clearance.Height + passageCells);
        }

        private static GridRect Around(GridPosition cell, int cells)
        {
            int size = cells + 1 + cells;
            return new GridRect(new GridPosition(cell.X - cells, cell.Y - cells), size, size);
        }
    }
}
