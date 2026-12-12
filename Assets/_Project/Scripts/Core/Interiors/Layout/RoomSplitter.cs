using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Splits a floor into rooms by cutting rectangles in two until no side is longer than the maximum room size.
    /// Cuts never cross the protected area (the stairs with their foot and head), so a flight stays in one room.
    /// </summary>
    public sealed class RoomSplitter
    {
        private readonly int _minRoomCells;
        private readonly int _maxRoomCells;
        private readonly Random _random;
        private GridRect? _protectedArea;

        public RoomSplitter(int minRoomCells, int maxRoomCells, Random random)
        {
            _minRoomCells = minRoomCells;
            _maxRoomCells = maxRoomCells;
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Splits <paramref name="footprint"/>; <paramref name="protectedArea"/> may be null.</summary>
        public RoomSplit Split(GridRect footprint, GridRect? protectedArea)
        {
            var rooms = new List<GridRect>();
            var walls = new List<WallLine>();
            _protectedArea = protectedArea;
            SplitInto(footprint, rooms, walls);
            return new RoomSplit(rooms, walls);
        }

        private void SplitInto(GridRect area, List<GridRect> rooms, List<WallLine> walls)
        {
            WallAxis? cutAxis = ChooseCutAxis(area);
            if (cutAxis == null)
            {
                rooms.Add(area);
                return;
            }

            List<int> cuts = AllowedCuts(area, cutAxis.Value);
            int cut = cuts[_random.Next(cuts.Count)];
            if (cutAxis == WallAxis.AlongY)
            {
                walls.Add(new WallLine(new GridPosition(cut, area.Min.Y), area.Height, WallAxis.AlongY));
                SplitInto(new GridRect(area.Min, cut - area.Min.X, area.Height), rooms, walls);
                SplitInto(new GridRect(new GridPosition(cut, area.Min.Y), area.XMax - cut, area.Height), rooms, walls);
                return;
            }

            walls.Add(new WallLine(new GridPosition(area.Min.X, cut), area.Width, WallAxis.AlongX));
            SplitInto(new GridRect(area.Min, area.Width, cut - area.Min.Y), rooms, walls);
            SplitInto(new GridRect(new GridPosition(area.Min.X, cut), area.Width, area.YMax - cut), rooms, walls);
        }

        // The longer side is cut first; a line along Y cuts the width, a line along X cuts the depth.
        private WallAxis? ChooseCutAxis(GridRect area)
        {
            var candidates = new List<WallAxis>();
            if (area.Width > _maxRoomCells)
            {
                candidates.Add(WallAxis.AlongY);
            }

            if (area.Height > _maxRoomCells)
            {
                candidates.Add(WallAxis.AlongX);
            }

            return candidates
                .OrderByDescending(axis => axis == WallAxis.AlongY ? area.Width : area.Height)
                .Where(axis => AllowedCuts(area, axis).Count > 0)
                .Select(axis => (WallAxis?)axis)
                .FirstOrDefault();
        }

        private List<int> AllowedCuts(GridRect area, WallAxis axis)
        {
            int low = (axis == WallAxis.AlongY ? area.Min.X : area.Min.Y) + _minRoomCells;
            int high = (axis == WallAxis.AlongY ? area.XMax : area.YMax) - _minRoomCells;
            var cuts = new List<int>();
            for (int cut = low; cut <= high; cut++)
            {
                if (!Crosses(area, axis, cut))
                {
                    cuts.Add(cut);
                }
            }

            return cuts;
        }

        private bool Crosses(GridRect area, WallAxis axis, int cut)
        {
            if (_protectedArea == null || !area.Overlaps(_protectedArea.Value))
            {
                return false;
            }

            GridRect guarded = _protectedArea.Value;
            return axis == WallAxis.AlongY
                ? cut > guarded.Min.X && cut < guarded.XMax
                : cut > guarded.Min.Y && cut < guarded.YMax;
        }
    }
}
