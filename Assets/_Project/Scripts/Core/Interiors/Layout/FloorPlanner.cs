using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Lays out the walls of one floor: rooms split around the stairs, a door in every interior wall, on the ground
    /// floor a front door in the south wall, and windows along the outside. Rooms get a placeholder kind; the caller
    /// names them. After <see cref="Lay"/>, <see cref="KeepClear"/> lists where furniture must not stand.
    /// </summary>
    public sealed class FloorPlanner
    {
        private static readonly RoomKind Unnamed = new RoomKind(RoomKind.DefaultId, RoomKind.DefaultId);

        private readonly StartHouseSettings _settings;
        private readonly Random _random;
        private readonly GridRect _footprint;
        private readonly OpeningPlanner _openings;
        private readonly List<GridRect> _keepClear = new List<GridRect>();
        private StairFlight _stairs;
        private List<WallLine> _allLines = new List<WallLine>();
        private bool _isGroundFloor;

        public FloorPlanner(StartHouseSettings settings, Random random, GridRect footprint)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _footprint = footprint;
            _openings = new OpeningPlanner(settings, random);
        }

        /// <summary>The front door, on the ground floor only; null until a ground floor is laid.</summary>
        public WallPiece Entrance { get; private set; }

        public IReadOnlyList<GridRect> KeepClear => _keepClear;

        public FloorLayout Lay(int index, StairFlight up, StairFlight down)
        {
            _stairs = up ?? down;
            RoomSplit split = new RoomSplitter(_settings.MinRoomCells, _settings.MaxRoomCells, _random).Split(_footprint, _stairs?.Clearance);
            List<LayoutRoom> rooms = split.Rooms.Select(area => new LayoutRoom(area, Unnamed)).ToList();
            var floor = new FloorLayout(index, _footprint, rooms).WithStairs(up, down);
            List<(WallLine Line, Facing Outward)> outside = OutsideLines();
            _allLines = outside.Select(side => side.Line).Concat(split.Walls).ToList();
            _isGroundFloor = index == 0;
            var walls = new List<WallPiece>();
            foreach (WallLine line in split.Walls)
            {
                WallOpening door = _openings.Door(line, Junctions(line), offset => IsDoorwayFree(line, offset));
                walls.AddRange(WallCutter.Cut(line, new[] { door }));
            }

            foreach ((WallLine line, Facing outward) in outside)
            {
                walls.AddRange(OutsideWall(line, outward));
            }

            _keepClear.AddRange(walls.Where(wall => wall.Kind == WallPieceKind.Door).Select(door => InteriorLayoutPlanner.DoorFront(door, _settings.PassageCells)));
            if (_stairs != null)
            {
                GridRect clearance = _stairs.Clearance;
                int passage = _settings.PassageCells;
                _keepClear.Add(new GridRect(new GridPosition(clearance.Min.X, clearance.Min.Y - passage), clearance.Width, clearance.Height + passage));
            }

            return floor.WithWalls(walls);
        }

        private List<WallPiece> OutsideWall(WallLine line, Facing outward)
        {
            IReadOnlyCollection<int> junctions = Junctions(line);
            bool hasFrontDoor = _isGroundFloor && outward == Facing.South;
            var openings = new List<WallOpening>();
            if (hasFrontDoor)
            {
                openings.Add(_openings.Door(line, junctions, offset => IsDoorwayFree(line, offset)));
            }

            openings.AddRange(_openings.Windows(line, junctions, openings));
            List<WallPiece> pieces = WallCutter.Cut(line, openings).Select(piece => piece.Exterior(outward)).ToList();
            if (hasFrontDoor)
            {
                Entrance = pieces.First(piece => piece.Kind == WallPieceKind.Door);
            }

            return pieces;
        }

        private List<(WallLine Line, Facing Outward)> OutsideLines()
        {
            int width = _footprint.Width;
            int depth = _footprint.Height;
            return new List<(WallLine, Facing)>
            {
                (new WallLine(new GridPosition(0, 0), width, WallAxis.AlongX), Facing.South),
                (new WallLine(new GridPosition(0, depth), width, WallAxis.AlongX), Facing.North),
                (new WallLine(new GridPosition(0, 0), depth, WallAxis.AlongY), Facing.West),
                (new WallLine(new GridPosition(width, 0), depth, WallAxis.AlongY), Facing.East),
            };
        }

        // Where other walls meet this line, as offsets along it.
        private IReadOnlyCollection<int> Junctions(WallLine line)
        {
            return _allLines
                .Where(other => !other.Equals(line))
                .SelectMany(other => new[] { line.InnerOffsetOf(other.Start), line.InnerOffsetOf(other.End) })
                .Where(offset => offset >= 0)
                .Distinct()
                .ToList();
        }

        // A doorway must not open straight onto the stairs.
        private bool IsDoorwayFree(WallLine line, int offset)
        {
            if (_stairs == null)
            {
                return true;
            }

            for (int step = 0; step < _settings.DoorWidthCells; step++)
            {
                GridPosition corner = line.CornerAt(offset + step);
                GridPosition before = line.Axis == WallAxis.AlongX ? new GridPosition(corner.X, corner.Y - 1) : new GridPosition(corner.X - 1, corner.Y);
                if (_stairs.Clearance.Contains(corner) || _stairs.Clearance.Contains(before))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
