using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Stands furniture against the walls of each room. Pieces keep a passage (<see cref="StartHouseSettings.PassageCells"/>)
    /// from each other and from room corners they do not touch, so people fit between them, stay off the given keep-clear areas (doorways,
    /// stairs), and are only kept when every free cell of the floor can still be reached.
    /// </summary>
    public sealed class FurniturePlacer
    {
        private const int AttemptsPerPiece = 12;
        private const int SideCount = 4;

        private readonly StartHouseSettings _settings;
        private readonly Random _random;

        public FurniturePlacer(StartHouseSettings settings, Random random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        /// <summary>Furnishes <paramref name="floor"/> and sets its furniture; <paramref name="reachFrom"/> must stay reachable from every free cell.</summary>
        public void Furnish(FloorLayout floor, IReadOnlyCollection<GridRect> keepClear, GridPosition reachFrom)
        {
            if (floor == null || keepClear == null)
            {
                throw new ArgumentNullException(floor == null ? nameof(floor) : nameof(keepClear));
            }

            var placed = new List<FurniturePiece>();
            foreach (LayoutRoom room in floor.Rooms)
            {
                int wanted = _random.Next(_settings.MinFurniturePerRoom, _settings.MaxFurniturePerRoom + 1);
                int added = 0;
                bool isStart = floor.Index == 0 && room == floor.Rooms.Last();
                for (int attempt = 0; attempt < wanted * AttemptsPerPiece && added < wanted; attempt++)
                {
                    FurniturePiece candidate = Candidate(room.Area);
                    if (Fits(candidate.Area, placed, keepClear) && KeepsFloorReachable(floor, placed.Append(candidate).ToList(), reachFrom))
                    {
                        // Teach the quiet and forced routes without changing footprints or consuming extra random rolls.
                        if (isStart && added < 2 && _settings.TallFurnitureShare > 0f && _settings.TallFurnitureShare < 1f)
                        {
                            candidate = new FurniturePiece(candidate.Area, added == 0 ? FurnitureHeight.Tall : FurnitureHeight.Low);
                        }

                        placed.Add(candidate);
                        added++;
                    }
                }
            }

            floor.WithFurniture(placed);
        }

        private FurniturePiece Candidate(GridRect room)
        {
            int along = _random.Next(_settings.MinFurnitureCells, _settings.MaxFurnitureCells + 1);
            int deep = _random.Next(_settings.MinFurnitureDepthCells, _settings.MaxFurnitureDepthCells + 1);
            FurnitureHeight height = _random.NextDouble() < _settings.TallFurnitureShare ? FurnitureHeight.Tall : FurnitureHeight.Low;
            int side = _random.Next(SideCount);
            bool isAlongX = side < 2;
            int length = isAlongX ? room.Width : room.Height;
            int offset = AlongOffset(length, along);
            GridRect area = side switch
            {
                0 => new GridRect(new GridPosition(room.Min.X + offset, room.Min.Y), along, deep),
                1 => new GridRect(new GridPosition(room.Min.X + offset, room.YMax - deep), along, deep),
                2 => new GridRect(new GridPosition(room.Min.X, room.Min.Y + offset), deep, along),
                _ => new GridRect(new GridPosition(room.XMax - deep, room.Min.Y + offset), deep, along),
            };
            return new FurniturePiece(area, height);
        }

        // Flush in a corner, or at least a passage from it, so no narrow dead gap is left beside the piece.
        private int AlongOffset(int length, int size)
        {
            int last = length - size;
            var offsets = new List<int> { 0, last };
            int gap = _settings.PassageCells;
            offsets.AddRange(Enumerable.Range(gap, Math.Max(0, last - gap - gap + 1)));
            return offsets[_random.Next(offsets.Count)];
        }

        private bool Fits(GridRect area, IReadOnlyList<FurniturePiece> placed, IReadOnlyCollection<GridRect> keepClear)
        {
            GridRect spaced = Grown(area, _settings.PassageCells);
            return !placed.Any(piece => spaced.Overlaps(piece.Area)) && !keepClear.Any(area.Overlaps);
        }

        private static bool KeepsFloorReachable(FloorLayout floor, IReadOnlyList<FurniturePiece> furniture, GridPosition reachFrom)
        {
            floor.WithFurniture(furniture);
            return FloorReach.IsAllReachable(floor, reachFrom);
        }

        private static GridRect Grown(GridRect area, int cells)
        {
            return new GridRect(new GridPosition(area.Min.X - cells, area.Min.Y - cells), area.Width + cells + cells, area.Height + cells + cells);
        }
    }
}
