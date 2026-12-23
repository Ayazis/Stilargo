using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;
using Stilargo.Core.Interiors.Layout;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>
    /// Dresses a finished layout with props and litter along the walls. It has its own random rolls and changes nothing
    /// in the layout, so rooms, furniture and search spots are the same with or without dressing. A prop that fits
    /// nowhere is left out. The same seed gives the same rooms.
    /// </summary>
    public sealed class RoomDressingPlanner
    {
        // Keeps these rolls apart from the layout's, which use the bare seed.
        private const int SeedSalt = 0x5D1E;
        private const int LitterAttemptsPerPiece = 6;

        private readonly RoomDressingSettings _dressing;
        private readonly StartHouseSettings _settings;
        private readonly StartHouseLook _look;

        public RoomDressingPlanner(RoomDressingSettings dressing, StartHouseSettings settings, StartHouseLook look)
        {
            _dressing = dressing ?? throw new ArgumentNullException(nameof(dressing));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _look = look ?? throw new ArgumentNullException(nameof(look));
        }

        private int PassageCells => (int)Math.Ceiling(_dressing.PassageMetres / _settings.CellMetres);

        public IReadOnlyList<DressingPiece> Plan(InteriorLayout layout, int seed)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var random = new Random(seed ^ SeedSalt);
            var pieces = new List<DressingPiece>();
            foreach (FloorLayout floor in layout.Floors)
            {
                IReadOnlyList<GridRect> passages = RoomKeepClear.Passages(floor, PassageCells);
                IReadOnlyList<GridRect> standing = RoomKeepClear.StandingSpots(layout, floor);
                GridPosition arrival = floor.StairsDown?.Head ?? layout.Entrance.Line.Start;
                var solids = new List<DressingPiece>();
                foreach (LayoutRoom room in floor.Rooms)
                {
                    pieces.AddRange(Dress(floor, room, (passages, standing, arrival, solids), random));
                }
            }

            return pieces;
        }

        private List<DressingPiece> Dress(FloorLayout floor, LayoutRoom room,
            (IReadOnlyList<GridRect> Passages, IReadOnlyList<GridRect> Standing, GridPosition Arrival, List<DressingPiece> Solids) site, Random random)
        {
            RoomDressing dressing = _dressing.For(room.Kind);
            var spots = new WallSpots(floor, room, (_settings.CellMetres, _look.WallThicknessMetres, _look.WindowSillMetres));
            List<GridRect> furniture = floor.Furniture.Select(piece => piece.Area).Where(room.Area.Overlaps).ToList();
            var placed = new List<DressingPiece>();
            foreach (PropSpec prop in dressing.Props)
            {
                DressingPiece piece = Shuffled(spots.For(prop), random).FirstOrDefault(candidate => Fits(candidate, placed, furniture, site.Passages)
                    && (!prop.IsSolid || LeavesRoomToWalk(candidate, placed, furniture, site.Standing) && KeepsFloorReachable(floor, site.Solids, candidate, site.Arrival)));
                if (piece == null)
                {
                    continue;
                }

                placed.Add(piece);
                if (prop.IsSolid)
                {
                    site.Solids.Add(piece);
                }
            }

            Strew(dressing.Litter, room, spots, candidate => Fits(candidate, placed, furniture, site.Passages), placed, random);
            return placed;
        }

        private void Strew(IReadOnlyList<PropSpec> litter, LayoutRoom room, WallSpots spots, Func<DressingPiece, bool> fits, List<DressingPiece> placed, Random random)
        {
            if (litter.Count == 0)
            {
                return;
            }

            float wallMetres = (room.Area.Width + room.Area.Height) * 2 * _settings.CellMetres;
            int wanted = (int)Math.Round(wallMetres * _dressing.LitterPerWallMetre);
            int added = 0;
            for (int attempt = 0; attempt < wanted * LitterAttemptsPerPiece && added < wanted; attempt++)
            {
                List<DressingPiece> candidates = spots.For(litter[random.Next(litter.Count)]).ToList();
                if (candidates.Count == 0)
                {
                    continue;
                }

                DressingPiece candidate = candidates[random.Next(candidates.Count)];
                if (fits(candidate))
                {
                    placed.Add(candidate);
                    added++;
                }
            }
        }

        private static bool Fits(DressingPiece candidate, IReadOnlyList<DressingPiece> placed, IReadOnlyList<GridRect> furniture, IReadOnlyList<GridRect> passages)
        {
            if (passages.Any(candidate.Area.Overlaps))
            {
                return false;
            }

            // Stains lie under everything, but two on the same spot would only double the dirt.
            return candidate.Prop.IsStain
                ? !placed.Any(piece => piece.Prop.IsStain && piece.Area.Overlaps(candidate.Area))
                : !furniture.Any(candidate.Area.Overlaps) && !placed.Any(piece => !piece.Prop.IsStain && piece.Area.Overlaps(candidate.Area));
        }

        private bool LeavesRoomToWalk(DressingPiece candidate, IReadOnlyList<DressingPiece> placed, IReadOnlyList<GridRect> furniture, IReadOnlyList<GridRect> standing)
        {
            int cells = PassageCells;
            var spaced = new GridRect(
                new GridPosition(candidate.Area.Min.X - cells, candidate.Area.Min.Y - cells),
                candidate.Area.Width + cells + cells,
                candidate.Area.Height + cells + cells);
            return !furniture.Any(spaced.Overlaps)
                && !placed.Any(piece => piece.Prop.IsSolid && spaced.Overlaps(piece.Area))
                && !standing.Any(candidate.Area.Overlaps);
        }

        // Tried on a copy of the floor, so the layout itself never learns about the dressing.
        private static bool KeepsFloorReachable(FloorLayout floor, IReadOnlyList<DressingPiece> solids, DressingPiece candidate, GridPosition arrival)
        {
            IEnumerable<FurniturePiece> blocked = solids.Append(candidate).Select(piece => new FurniturePiece(piece.Area, FurnitureHeight.Low));
            FloorLayout copy = new FloorLayout(floor.Index, floor.Footprint, floor.Rooms)
                .WithWalls(floor.Walls)
                .WithStairs(floor.StairsUp, floor.StairsDown)
                .WithFurniture(floor.Furniture.Concat(blocked).ToList());
            return FloorReach.IsAllReachable(copy, arrival);
        }

        private static List<DressingPiece> Shuffled(IEnumerable<DressingPiece> spots, Random random)
        {
            return spots.Select(spot => (Spot: spot, Order: random.Next())).OrderBy(roll => roll.Order).Select(roll => roll.Spot).ToList();
        }
    }
}
