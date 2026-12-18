using System;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Pick the middle of a clear passage along a furniture face, leaving room for the agent's radius.</summary>
    public static class FurnitureAccess
    {
        public static GridPosition Approach(FloorLayout floor, LayoutRoom room, GridRect area)
        {
            return floor.FreeCells(room)
                .Where(cell => IsAlongFace(cell, area))
                .OrderByDescending(cell => HasClearance(floor, room, cell))
                .ThenByDescending(cell => IsAlongLongFace(cell, area))
                .ThenBy(cell => DistanceToEdge(cell, area))
                .First();
        }

        private static bool IsAlongFace(GridPosition cell, GridRect area)
        {
            return (cell.X >= area.Min.X && cell.X < area.XMax)
                || (cell.Y >= area.Min.Y && cell.Y < area.YMax);
        }

        // Drawers and doors are on the long side, so people stand there when they can.
        private static bool IsAlongLongFace(GridPosition cell, GridRect area)
        {
            bool isAlongX = cell.X >= area.Min.X && cell.X < area.XMax;
            bool isAlongY = cell.Y >= area.Min.Y && cell.Y < area.YMax;
            return area.Width >= area.Height ? isAlongX : isAlongY;
        }

        private static int DistanceToEdge(GridPosition cell, GridRect area)
        {
            int dx = Math.Max(area.Min.X - cell.X, cell.X - area.XMax + 1);
            int dy = Math.Max(area.Min.Y - cell.Y, cell.Y - area.YMax + 1);
            return Math.Max(dx, dy);
        }

        private static bool HasClearance(FloorLayout floor, LayoutRoom room, GridPosition cell)
        {
            var around = new GridRect(new GridPosition(cell.X - 1, cell.Y - 1), 3, 3);
            return around.Cells().All(point => room.Area.Contains(point) && !floor.IsBlocked(point));
        }
    }
}
