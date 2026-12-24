using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.BreakIns
{
    /// <summary>Which windows of a floor have room behind them to climb in: no furniture or stairs before their middle.</summary>
    public static class ClimbableWindows
    {
        private const int FreeCells = 2;

        public static IReadOnlyList<WallPiece> In(FloorLayout floor)
        {
            if (floor == null)
            {
                throw new ArgumentNullException(nameof(floor));
            }

            return floor.Walls
                .Where(wall => wall.IsExterior && wall.Kind == WallPieceKind.Window && HasRoomBehind(floor, wall))
                .ToList();
        }

        private static bool HasRoomBehind(FloorLayout floor, WallPiece window)
        {
            return Enumerable.Range(0, FreeCells).All(depth => !floor.IsBlocked(CellBehind(window, depth)));
        }

        // A line at y = k has cell row k on its north side and k - 1 on its south side; the same goes for columns.
        private static GridPosition CellBehind(WallPiece window, int depth)
        {
            GridPosition middle = window.Line.CornerAt(window.Line.Length / 2);
            switch (window.Outward)
            {
                case Facing.North:
                    return new GridPosition(middle.X, middle.Y - 1 - depth);
                case Facing.South:
                    return new GridPosition(middle.X, middle.Y + depth);
                case Facing.East:
                    return new GridPosition(middle.X - 1 - depth, middle.Y);
                default:
                    return new GridPosition(middle.X + depth, middle.Y);
            }
        }
    }
}
