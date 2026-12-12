using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Lays out the start house from <see cref="StartHouseSettings"/>: one straight flight of stairs along the north
    /// wall per storey, rooms split around it, one door in every interior wall (so every room is reachable), a front
    /// door in the south wall, windows along the outside, and furniture against the walls. Room kinds come from the
    /// <c>Interiors.json</c> template, nearest the entrance (or the stairs, upstairs) first; the match starts in the
    /// ground-floor room furthest from the front door. The same seed gives the same house.
    /// </summary>
    public sealed class InteriorLayoutPlanner
    {
        private readonly StartHouseSettings _settings;
        private readonly InteriorSettings _interiors;

        public InteriorLayoutPlanner(StartHouseSettings settings, InteriorSettings interiors)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _interiors = interiors ?? throw new ArgumentNullException(nameof(interiors));
        }

        public InteriorLayout Plan(int seed)
        {
            var random = new Random(seed);
            var footprint = new GridRect(new GridPosition(0, 0), _settings.WidthCells, _settings.DepthCells);
            StairFlight stairs = _settings.Storeys > 1 ? Stairs() : null;
            var floors = new List<FloorLayout>();
            WallPiece entrance = null;
            for (int index = 0; index < _settings.Storeys; index++)
            {
                var planner = new FloorPlanner(_settings, random, footprint);
                FloorLayout laid = planner.Lay(index, index < _settings.Storeys - 1 ? stairs : null, index > 0 ? stairs : null);
                entrance = entrance ?? planner.Entrance;
                GridPosition arrival = index == 0 ? EntranceCell(entrance) : stairs.Head;
                FloorLayout floor = Named(laid, arrival);
                new FurniturePlacer(_settings, random).Furnish(floor, planner.KeepClear, arrival);
                floors.Add(floor);
            }

            return new InteriorLayout(floors, entrance, floors[0].Rooms.Last());
        }

        private StairFlight Stairs()
        {
            int width = _settings.StairWidthCells;
            int landing = _settings.PassageCells;
            return new StairFlight(new GridRect(new GridPosition(landing, _settings.DepthCells - width), _settings.StairLengthCells, width), landing);
        }

        private static GridPosition EntranceCell(WallPiece entrance)
        {
            return new GridPosition(entrance.Line.Start.X, 0);
        }

        // Rebuilds the floor with its rooms named and ordered by walking distance from where people arrive.
        private FloorLayout Named(FloorLayout floor, GridPosition arrival)
        {
            Dictionary<GridPosition, int> distances = FloorReach.From(floor, arrival);
            List<GridRect> ordered = floor.Rooms
                .OrderBy(room => room.Area.Cells().Where(distances.ContainsKey).Select(cell => distances[cell]).DefaultIfEmpty(int.MaxValue).Min())
                .Select(room => room.Area)
                .ToList();
            InteriorTemplate template = _interiors.TemplateNamed(_settings.TemplateKey);
            FloorPlan plan = floor.Index == 0 ? template.Ground : template.Upper;
            List<LayoutRoom> rooms = ordered.Select((area, order) => new LayoutRoom(area, _interiors.KindOf(plan.KindAt(order)))).ToList();
            return new FloorLayout(floor.Index, floor.Footprint, rooms)
                .WithWalls(floor.Walls)
                .WithStairs(floor.StairsUp, floor.StairsDown);
        }

        /// <summary>The space <paramref name="depthCells"/> deep on both sides of a doorway; furniture keeps off it.</summary>
        public static GridRect DoorFront(WallPiece door, int depthCells)
        {
            WallLine line = door.Line;
            return line.Axis == WallAxis.AlongX
                ? new GridRect(new GridPosition(line.Start.X, line.Start.Y - depthCells), line.Length, depthCells + depthCells)
                : new GridRect(new GridPosition(line.Start.X - depthCells, line.Start.Y), depthCells + depthCells, line.Length);
        }
    }
}
