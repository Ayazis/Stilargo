using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>
    /// Every spot in a room where a prop could stand, as its place and height allow: with its back to a wall, or out on the
    /// floor.
    /// </summary>
    public sealed class WallSpots
    {
        private const float Half = 0.5f;
        private const int CellsClearOfWalls = 1;

        // Fronts of props with their back to the south, west, north and east wall.
        private static readonly Facing[] Fronts = { Facing.North, Facing.East, Facing.South, Facing.West };

        private readonly FloorLayout _floor;
        private readonly LayoutRoom _room;
        private readonly (float CellMetres, float WallMetres, float SillMetres) _sizes;

        public WallSpots(FloorLayout floor, LayoutRoom room, (float CellMetres, float WallMetres, float SillMetres) sizes)
        {
            _floor = floor ?? throw new ArgumentNullException(nameof(floor));
            _room = room ?? throw new ArgumentNullException(nameof(room));
            _sizes = sizes;
        }

        public IEnumerable<DressingPiece> For(PropSpec prop)
        {
            if (prop == null)
            {
                throw new ArgumentNullException(nameof(prop));
            }

            return Fronts.SelectMany(front => prop.Place == PropPlace.Floor ? OnFloor(prop, front) : OnWall(prop, front));
        }

        private IEnumerable<DressingPiece> OnWall(PropSpec prop, Facing front)
        {
            bool isAlongX = IsAlongX(front);
            int wallLength = isAlongX ? _room.Area.Width : _room.Area.Height;
            int depth = CellsFor(prop.DepthMetres + (_sizes.WallMetres * Half));
            if (depth > (isAlongX ? _room.Area.Height : _room.Area.Width))
            {
                yield break;
            }

            foreach ((int offset, int length) in Stretches(prop, front, wallLength))
            {
                GridRect area = AreaOn(front, (offset, length), depth);
                if (!StandsInFrontOfAWindow(prop, area, front))
                {
                    yield return Placed(prop, area, front);
                }
            }
        }

        private IEnumerable<DressingPiece> OnFloor(PropSpec prop, Facing front)
        {
            int along = CellsFor(prop.WidthMetres);
            int across = CellsFor(prop.DepthMetres);
            (int width, int depth) = IsAlongX(front) ? (along, across) : (across, along);
            GridRect room = _room.Area;
            for (int x = room.Min.X + CellsClearOfWalls; x + width + CellsClearOfWalls <= room.XMax; x++)
            {
                for (int y = room.Min.Y + CellsClearOfWalls; y + depth + CellsClearOfWalls <= room.YMax; y++)
                {
                    var area = new GridRect(new GridPosition(x, y), width, depth);
                    yield return new DressingPiece(prop, _floor.Index, area)
                        .StandingAt((x + (width * Half)) * _sizes.CellMetres, (y + (depth * Half)) * _sizes.CellMetres, front);
                }
            }
        }

        // Stretches along the wall, in cells from its west or south end.
        private IEnumerable<(int Offset, int Length)> Stretches(PropSpec prop, Facing front, int wallLength)
        {
            int length = CellsFor(prop.WidthMetres);
            if (length > wallLength)
            {
                return Enumerable.Empty<(int, int)>();
            }

            int last = wallLength - length;
            switch (prop.Place)
            {
                case PropPlace.UnderWindow:
                    return WindowsOn(front).Where(window => window.Length >= length);
                case PropPlace.Corner:
                    return new[] { (IsCornerAtTheFarEnd(front) ? last : 0, length) };
                default:
                    return Enumerable.Range(0, last + 1).Select(offset => (offset, length));
            }
        }

        // A corner model fills the west end of a north wall. Turned with its front, that end lands at the east end of a
        // south wall and the north end of an east wall, which are the far ends of those stretches.
        private static bool IsCornerAtTheFarEnd(Facing front)
        {
            return front == Facing.North || front == Facing.West;
        }

        private IEnumerable<(int Offset, int Length)> WindowsOn(Facing front)
        {
            bool isAlongX = IsAlongX(front);
            int start = isAlongX ? _room.Area.Min.X : _room.Area.Min.Y;
            int end = isAlongX ? _room.Area.XMax : _room.Area.YMax;
            foreach (WallPiece wall in _floor.Walls.Where(wall => wall.Kind == WallPieceKind.Window && IsBehind(wall.Line, front)))
            {
                int from = isAlongX ? wall.Line.Start.X : wall.Line.Start.Y;
                if (from >= start && from + wall.Line.Length <= end)
                {
                    yield return (from - start, wall.Line.Length);
                }
            }
        }

        private bool IsBehind(WallLine line, Facing front)
        {
            GridRect room = _room.Area;
            switch (front)
            {
                case Facing.North:
                    return line.Axis == WallAxis.AlongX && line.Start.Y == room.Min.Y;
                case Facing.South:
                    return line.Axis == WallAxis.AlongX && line.Start.Y == room.YMax;
                case Facing.East:
                    return line.Axis == WallAxis.AlongY && line.Start.X == room.Min.X;
                default:
                    return line.Axis == WallAxis.AlongY && line.Start.X == room.XMax;
            }
        }

        private bool StandsInFrontOfAWindow(PropSpec prop, GridRect area, Facing front)
        {
            if (prop.Place == PropPlace.UnderWindow || prop.HeightMetres <= _sizes.SillMetres)
            {
                return false;
            }

            bool isAlongX = IsAlongX(front);
            int start = isAlongX ? area.Min.X - _room.Area.Min.X : area.Min.Y - _room.Area.Min.Y;
            int end = start + (isAlongX ? area.Width : area.Height);
            return WindowsOn(front).Any(window => window.Offset < end && start < window.Offset + window.Length);
        }

        private GridRect AreaOn(Facing front, (int Offset, int Length) stretch, int depth)
        {
            GridRect room = _room.Area;
            switch (front)
            {
                case Facing.North:
                    return new GridRect(new GridPosition(room.Min.X + stretch.Offset, room.Min.Y), stretch.Length, depth);
                case Facing.South:
                    return new GridRect(new GridPosition(room.Min.X + stretch.Offset, room.YMax - depth), stretch.Length, depth);
                case Facing.East:
                    return new GridRect(new GridPosition(room.Min.X, room.Min.Y + stretch.Offset), depth, stretch.Length);
                default:
                    return new GridRect(new GridPosition(room.XMax - depth, room.Min.Y + stretch.Offset), depth, stretch.Length);
            }
        }

        // The back touches the wall's face, which stands half a wall into the room.
        private DressingPiece Placed(PropSpec prop, GridRect area, Facing front)
        {
            float cell = _sizes.CellMetres;
            float fromLine = (_sizes.WallMetres + prop.DepthMetres) * Half;
            float middleEast = (area.Min.X + (area.Width * Half)) * cell;
            float middleNorth = (area.Min.Y + (area.Height * Half)) * cell;
            if (prop.Place == PropPlace.Corner)
            {
                float intoCorner = (_sizes.WallMetres + prop.WidthMetres) * Half;
                float along = IsCornerAtTheFarEnd(front)
                    ? ((IsAlongX(front) ? area.XMax : area.YMax) * cell) - intoCorner
                    : ((IsAlongX(front) ? area.Min.X : area.Min.Y) * cell) + intoCorner;
                middleEast = IsAlongX(front) ? along : middleEast;
                middleNorth = IsAlongX(front) ? middleNorth : along;
            }

            var piece = new DressingPiece(prop, _floor.Index, area);
            switch (front)
            {
                case Facing.North:
                    return piece.StandingAt(middleEast, (area.Min.Y * cell) + fromLine, front);
                case Facing.South:
                    return piece.StandingAt(middleEast, (area.YMax * cell) - fromLine, front);
                case Facing.East:
                    return piece.StandingAt((area.Min.X * cell) + fromLine, middleNorth, front);
                default:
                    return piece.StandingAt((area.XMax * cell) - fromLine, middleNorth, front);
            }
        }

        private int CellsFor(float metres)
        {
            // A hair of slack, so 0.5 m is one cell however the float rounds.
            const float slackCells = 0.001f;
            return Math.Max(1, (int)Math.Ceiling((metres / _sizes.CellMetres) - slackCells));
        }

        private static bool IsAlongX(Facing front)
        {
            return front == Facing.North || front == Facing.South;
        }
    }
}
