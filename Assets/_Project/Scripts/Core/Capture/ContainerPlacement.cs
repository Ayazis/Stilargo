using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Capture
{
    public sealed class ContainerPlacement
    {
        private readonly StartHouseSettings _settings;
        private readonly Func<GridPosition, int, Vector3> _point;

        public ContainerPlacement(StartHouseSettings settings, Func<GridPosition, int, Vector3> point)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _point = point ?? throw new ArgumentNullException(nameof(point));
        }

        /// <summary>A pile of loose planks on the walkable cell furthest from the room's middle, out of the way of the usual spot to stand.</summary>
        public SearchContainer WoodPileIn(FloorLayout floor, int index)
        {
            Vector3 centre = _point(floor.FreeCells(floor.Rooms[index]).Last(), floor.Index);
            return new SearchContainer(null, centre, _settings) { Approach = centre, IsWoodPile = true };
        }

        /// <summary>A place in plain sight on top of a piece of furniture.</summary>
        public SearchContainer OnTopOf(SearchContainer furniture)
        {
            return new SearchContainer(null, furniture.Centre, _settings, furniture.Piece) { Approach = furniture.Approach, IsInPlainSight = true };
        }

        /// <summary>
        /// The furniture furthest from the room's doors. Low furniture goes first: a cupboard creaks loud enough to wake
        /// a guard anywhere in the room.
        /// </summary>
        public static SearchContainer FurthestFromDoors(FloorLayout floor, int index, IReadOnlyList<SearchContainer> containers)
        {
            GridRect room = floor.Rooms[index].Area;
            List<Vector2> doors = floor.Walls
                .Where(wall => wall.Kind == WallPieceKind.Door && wall.Line.Borders(room))
                .Select(wall => (Corner(wall.Line.Start) + Corner(wall.Line.End)) / 2f)
                .ToList();
            return containers
                .OrderBy(item => item.IsCupboard)
                .ThenByDescending(item => item.Piece == null || doors.Count == 0 ? 0f : doors.Min(door => Vector2.Distance(door, Middle(item.Piece.Area))))
                .First();
        }

        private static Vector2 Corner(GridPosition corner)
        {
            return new Vector2(corner.X, corner.Y);
        }

        private static Vector2 Middle(GridRect area)
        {
            return Corner(area.Min) + (new Vector2(area.Width, area.Height) / 2f);
        }

        public IReadOnlyList<SearchContainer> InRoom(FloorLayout floor, int index)
        {
            LayoutRoom room = floor.Rooms[index];
            var containers = new List<SearchContainer>();
            foreach (FurniturePiece piece in floor.Furniture.Where(piece => room.Area.Contains(piece.Area.Min)))
            {
                GridRect area = piece.Area;
                var last = new GridPosition(area.XMax - 1, area.YMax - 1);
                Vector3 centre = (_point(area.Min, floor.Index) + _point(last, floor.Index)) / 2f;
                GridPosition approach = FurnitureAccess.Approach(floor, room, area);
                containers.Add(new SearchContainer(piece, centre, _settings) { Approach = _point(approach, floor.Index) });
            }

            // A tight room may have no legal furniture footprint. It still needs a reachable stash.
            if (containers.Count == 0)
            {
                Vector3 centre = _point(floor.FreeCells(room).First(), floor.Index);
                containers.Add(new SearchContainer(null, centre, _settings) { Approach = centre });
            }

            return containers;
        }
    }
}
