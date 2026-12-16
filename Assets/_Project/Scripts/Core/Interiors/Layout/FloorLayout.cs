using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// One laid-out floor: its rooms, walls (with doors and windows), furniture and stairs, and the rules for walking
    /// across it cell by cell. Stairs up start on this floor; stairs down are the flight from the floor below, whose
    /// cells are a hole here.
    /// </summary>
    public sealed class FloorLayout
    {
        public FloorLayout(int index, GridRect footprint, IReadOnlyList<LayoutRoom> rooms)
        {
            if (index < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(index), index, "Floor index must not be negative.");
            }

            if (rooms == null || rooms.Count == 0 || rooms.Any(room => room == null))
            {
                throw new ArgumentException("A floor has at least one room and no null rooms.", nameof(rooms));
            }

            Index = index;
            Footprint = footprint;
            Rooms = rooms.ToList();
        }

        /// <summary>0 is the ground floor.</summary>
        public int Index { get; }

        public GridRect Footprint { get; }

        public IReadOnlyList<LayoutRoom> Rooms { get; }

        public IReadOnlyList<WallPiece> Walls { get; private set; } = Array.Empty<WallPiece>();

        public IReadOnlyList<FurniturePiece> Furniture { get; private set; } = Array.Empty<FurniturePiece>();

        /// <summary>The flight up to the next floor, or null on the top floor.</summary>
        public StairFlight StairsUp { get; private set; }

        /// <summary>The flight coming up from the floor below, or null on the ground floor.</summary>
        public StairFlight StairsDown { get; private set; }

        public FloorLayout WithWalls(IReadOnlyList<WallPiece> walls)
        {
            Walls = RequireNoNulls(walls, nameof(walls));
            return this;
        }

        public FloorLayout WithFurniture(IReadOnlyList<FurniturePiece> furniture)
        {
            Furniture = RequireNoNulls(furniture, nameof(furniture));
            return this;
        }

        public FloorLayout WithStairs(StairFlight up, StairFlight down)
        {
            StairsUp = up;
            StairsDown = down;
            return this;
        }

        /// <summary>True when nobody can stand on the cell: outside the house, under furniture, or on stairs or a stair hole.</summary>
        public bool IsBlocked(GridPosition cell)
        {
            if (!Footprint.Contains(cell))
            {
                return true;
            }

            if (StairsUp != null && StairsUp.Area.Contains(cell))
            {
                return true;
            }

            if (StairsDown != null && StairsDown.Area.Contains(cell))
            {
                return true;
            }

            return Furniture.Any(piece => piece.Area.Contains(cell));
        }

        /// <summary>True when someone on <paramref name="from"/> can walk to the neighbouring cell <paramref name="to"/>.</summary>
        public bool CanStep(GridPosition from, GridPosition to)
        {
            if (Math.Abs(from.X - to.X) + Math.Abs(from.Y - to.Y) != 1 || IsBlocked(to))
            {
                return false;
            }

            return !Walls.Any(wall => wall.BlocksMovement && wall.Line.Separates(from, to));
        }

        /// <summary>The room a cell belongs to, or null outside the house.</summary>
        public LayoutRoom RoomAt(GridPosition cell)
        {
            return Rooms.FirstOrDefault(room => room.Area.Contains(cell));
        }

        /// <summary>Walkable cells nearest the room's middle first, for spawning and navigation.</summary>
        public IEnumerable<GridPosition> FreeCells(LayoutRoom room)
        {
            GridRect area = room.Area;
            double middleX = area.Min.X + (area.Width / 2.0);
            double middleY = area.Min.Y + (area.Height / 2.0);
            return area.Cells()
                .Where(cell => !IsBlocked(cell))
                .OrderBy(cell => Math.Pow(cell.X + 0.5 - middleX, 2) + Math.Pow(cell.Y + 0.5 - middleY, 2));
        }

        private static IReadOnlyList<T> RequireNoNulls<T>(IReadOnlyList<T> items, string name)
            where T : class
        {
            if (items == null || items.Any(item => item == null))
            {
                throw new ArgumentException("Must be given and not contain null.", name);
            }

            return items.ToList();
        }
    }
}
