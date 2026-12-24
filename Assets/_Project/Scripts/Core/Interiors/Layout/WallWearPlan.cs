using System;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Decides what a hundred years left of every wall of the start house. Plaster hangs in long sheets that run on over
    /// several wall models, never beside an opening, at the end of a wall or under the open sky. Whether a sheet crosses the joint between two
    /// models depends on the joint alone, so both models always agree.
    /// </summary>
    public sealed class WallWearPlan
    {
        private const float CellMetres = 0.5f;

        // A sheet reaches at least this far past a joint it crosses.
        private const float OverlapCells = 0.5f;
        private const float IslandShare = 0.5f;

        // A hole needs a metre of wall.
        private const int HoledCells = 2;
        private const int HoleSalt = 7;

        private readonly WallWearSettings _settings;
        private readonly RoofOpening _roof;

        public WallWearPlan(WallWearSettings settings, RoofOpening roof)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _roof = roof ?? throw new ArgumentNullException(nameof(roof));
        }

        /// <summary>The wear of a wall model that stands on <paramref name="module"/>, a part of <paramref name="piece"/>.</summary>
        public WallWear Of(FloorLayout floor, WallPiece piece, WallLine module)
        {
            if (floor == null || piece == null)
            {
                throw new ArgumentNullException(floor == null ? nameof(floor) : nameof(piece));
            }

            int wall = WallNumber(floor.Index, module);
            int start = AlongOf(module.Start, module.Axis);

            // Counting along the wall gives two long models side by side a different variant.
            int variant = (start / WallModules.LongestCells) + PlaceScatter.Number(wall, 0);
            bool isFlipped = PlaceScatter.Number(wall, start) % 2 == 0;
            if (Enumerable.Range(0, module.Length).All(cell => IsUnderOpenSky(floor, module.Part(cell, 1))))
            {
                return new WallWear(WallWearKind.Ruined, variant, isFlipped);
            }

            if (piece.Kind != WallPieceKind.Solid)
            {
                return new WallWear(WallWearKind.Bare, variant, isFlipped);
            }

            bool isStartHeld = IsHeld(floor, module.Axis, module.Start);
            bool isEndHeld = IsHeld(floor, module.Axis, module.End);
            if (isStartHeld != isEndHeld)
            {
                WallWearKind edge = HasHole(floor, piece, module) ? WallWearKind.EdgeHoled : WallWearKind.Edge;
                return new WallWear(edge, variant, isStartHeld == piece.IsStartAtLeft);
            }

            return new WallWear(isStartHeld ? HeldKind(floor, piece, module) : OpenKind(floor, piece, module), variant, isFlipped);
        }

        private WallWearKind HeldKind(FloorLayout floor, WallPiece piece, WallLine module)
        {
            return HasHole(floor, piece, module) ? WallWearKind.HeldHoled : WallWearKind.Held;
        }

        private WallWearKind OpenKind(FloorLayout floor, WallPiece piece, WallLine module)
        {
            if (HasHole(floor, piece, module))
            {
                return WallWearKind.Holed;
            }

            return HasOwnSheet(floor, module) ? WallWearKind.Island : WallWearKind.Bare;
        }

        // An outer wall only has holes where no plaster crosses its ends: there are no other models of it.
        private bool HasHole(FloorLayout floor, WallPiece piece, WallLine module)
        {
            bool isPlasterAtAnEnd = IsHeld(floor, module.Axis, module.Start) || IsHeld(floor, module.Axis, module.End);
            if (module.Length < HoledCells || (piece.IsExterior && isPlasterAtAnEnd))
            {
                return false;
            }

            float share = piece.IsExterior ? _settings.HoleShare : _settings.InnerHoleShare;
            int place = PlaceScatter.Number(WallNumber(floor.Index, module), HoleSalt);
            return PlaceScatter.Share(place, AlongOf(module.Start, module.Axis)) < share;
        }

        private bool IsHeld(FloorLayout floor, WallAxis axis, GridPosition joint)
        {
            float at = AlongOf(joint, axis);
            return IsWallOnBothSides(floor, axis, joint)
                && !IsUnderOpenSky(floor, new WallLine(joint, 1, axis))
                && !IsUnderOpenSky(floor, new WallLine(Before(joint, axis), 1, axis))
                && PlasterCells(floor, new WallLine(joint, 1, axis), (at - OverlapCells, at + OverlapCells)) >= OverlapCells * 2f;
        }

        // Beside an opening and where the wall ends, a sheet would show its sawn-off edge.
        private static bool IsWallOnBothSides(FloorLayout floor, WallAxis axis, GridPosition joint)
        {
            return IsSolid(floor, axis, Before(joint, axis)) && IsSolid(floor, axis, joint);
        }

        private static bool IsSolid(FloorLayout floor, WallAxis axis, GridPosition cell)
        {
            int along = AlongOf(cell, axis);
            return floor.Walls.Any(piece => piece.Kind == WallPieceKind.Solid && piece.Line.Axis == axis
                && AcrossOf(piece.Line.Start, axis) == AcrossOf(cell, axis)
                && along >= AlongOf(piece.Line.Start, axis) && along < AlongOf(piece.Line.End, axis));
        }

        // Only the top storey lies open to the sky. In a house of one storey the ground-floor walls stay whole under the
        // fallen roof: there are no crumbled models of them.
        private bool IsUnderOpenSky(FloorLayout floor, WallLine cell)
        {
            return floor.Index > 0 && floor.StairsUp == null && _roof.IsOver(floor.Footprint, cell);
        }

        private bool HasOwnSheet(FloorLayout floor, WallLine module)
        {
            float start = AlongOf(module.Start, module.Axis);
            return PlasterCells(floor, module, (start, start + module.Length)) >= module.Length * IslandShare;
        }

        // Walks along the wall, sheet after gap after sheet, and adds up what covers the stretch. Every length is drawn
        // from the wall and the sheet's number, so each part of the wall sees the same sheets.
        private float PlasterCells(FloorLayout floor, WallLine wall, (float Start, float End) stretch)
        {
            float share = floor.Index == 0 ? _settings.GroundPlasterShare : _settings.UpperPlasterShare;
            if (share <= 0f)
            {
                return 0f;
            }

            int number = WallNumber(floor.Index, wall);
            float covered = 0f;
            float start = AlongOf(floor.Footprint.Min, wall.Axis) - (PlaceScatter.Share(number, -1) * _settings.LongestSheetMetres / CellMetres);
            for (int sheet = 0; start < stretch.End; sheet++)
            {
                float metres = _settings.ShortestSheetMetres + (PlaceScatter.Share(number, sheet) * (_settings.LongestSheetMetres - _settings.ShortestSheetMetres));
                float end = start + (metres / CellMetres);
                covered += Math.Max(0f, Math.Min(end, stretch.End) - Math.Max(start, stretch.Start));
                start = end + ((end - start) * (1f - share) / share);
            }

            return covered;
        }

        private static GridPosition Before(GridPosition joint, WallAxis axis)
        {
            return axis == WallAxis.AlongX ? new GridPosition(joint.X - 1, joint.Y) : new GridPosition(joint.X, joint.Y - 1);
        }

        private static int AlongOf(GridPosition corner, WallAxis axis)
        {
            return axis == WallAxis.AlongX ? corner.X : corner.Y;
        }

        private static int AcrossOf(GridPosition corner, WallAxis axis)
        {
            return axis == WallAxis.AlongX ? corner.Y : corner.X;
        }

        private static int WallNumber(int floorIndex, WallLine wall)
        {
            return PlaceScatter.Number(PlaceScatter.Number(floorIndex, (int)wall.Axis), AcrossOf(wall.Start, wall.Axis));
        }
    }
}
