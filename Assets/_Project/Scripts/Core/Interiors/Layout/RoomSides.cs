using System;
using System.Collections.Generic;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Tells which rooms a wall separates, splitting it where another wall meets it and the room changes.</summary>
    public static class RoomSides
    {
        public static IReadOnlyList<WallRun> Of(FloorLayout floor, WallPiece piece)
        {
            if (floor == null || piece == null)
            {
                throw new ArgumentNullException(floor == null ? nameof(floor) : nameof(piece));
            }

            WallLine line = piece.Line;
            var runs = new List<WallRun>();
            int start = 0;
            (LayoutRoom before, LayoutRoom beyond) = RoomsAt(floor, line, 0);
            for (int step = 1; step <= line.Length; step++)
            {
                (LayoutRoom nextBefore, LayoutRoom nextBeyond) = step < line.Length ? RoomsAt(floor, line, step) : (null, null);
                if (step < line.Length && nextBefore == before && nextBeyond == beyond)
                {
                    continue;
                }

                runs.Add(new WallRun(line.Part(start, step - start), before, beyond));
                start = step;
                before = nextBefore;
                beyond = nextBeyond;
            }

            return runs;
        }

        private static (LayoutRoom Before, LayoutRoom Beyond) RoomsAt(FloorLayout floor, WallLine line, int step)
        {
            GridPosition beyond = line.CornerAt(step);
            GridPosition before = line.Axis == WallAxis.AlongX
                ? new GridPosition(beyond.X, beyond.Y - 1)
                : new GridPosition(beyond.X - 1, beyond.Y);
            return (floor.RoomAt(before), floor.RoomAt(beyond));
        }
    }
}
