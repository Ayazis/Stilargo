using System;
using System.Collections.Generic;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Where the wall models are broken open, in metres from their middle, seen from the front: left is negative. The numbers
    /// go with the models of <c>Tools/Art/build_start_house_shell.py</c>, in the order of their variants.
    /// </summary>
    public sealed class WallHoleShape
    {
        private const int FourCells = 4;
        private const int ThreeCells = 3;
        private const int TwoCells = 2;

        private static readonly WallHoleShape Whole = null;

        private static readonly Dictionary<(WallWearKind Kind, bool IsExterior, int Cells), WallHoleShape[]> Shapes =
            new Dictionary<(WallWearKind, bool, int), WallHoleShape[]>
            {
                { (WallWearKind.Holed, true, FourCells), new[] { Hole(-0.6f, 0.3f), Hole(-0.19f, 0.63f), Hole(-0.52f, 0.48f) } },
                { (WallWearKind.Holed, true, ThreeCells), new[] { Hole(-0.31f, 0.43f), Hole(-0.51f, 0.35f) } },
                { (WallWearKind.Holed, true, TwoCells), new[] { Hole(-0.27f, 0.27f) } },
                {
                    (WallWearKind.Holed, false, FourCells),
                    new[] { Hole(-0.3f, 0.29f), Bite(-0.37f, 0.57f), Hole(-0.53f, 0.55f), Bite(-0.75f, 0.65f), Hole(-0.45f, 0.42f) }
                },
                { (WallWearKind.Holed, false, ThreeCells), new[] { Hole(-0.42f, 0.35f), Bite(-0.45f, 0.5f) } },
                { (WallWearKind.Holed, false, TwoCells), new[] { Hole(-0.24f, 0.24f) } },
                {
                    (WallWearKind.HeldHoled, false, FourCells),
                    new[] { Hole(-0.53f, 0.55f), Bite(-0.45f, 0.75f), Hole(-0.45f, 0.42f), Bite(-0.67f, 0.67f) }
                },
                { (WallWearKind.HeldHoled, false, ThreeCells), new[] { Hole(-0.29f, 0.3f), Bite(-0.5f, 0.37f) } },
                { (WallWearKind.HeldHoled, false, TwoCells), new[] { Hole(-0.25f, 0.24f) } },
                {
                    (WallWearKind.EdgeHoled, false, FourCells),
                    new[] { Hole(-0.42f, 0.45f), Bite(-0.65f, 0.75f), Hole(-0.42f, 0.35f), Bite(-0.62f, 0.12f) }
                },
                { (WallWearKind.EdgeHoled, false, ThreeCells), new[] { Hole(-0.46f, 0.45f), Bite(-0.5f, 0.5f) } },
                { (WallWearKind.EdgeHoled, false, TwoCells), new[] { Hole(-0.18f, 0.22f) } },

                // The deep notches in the crumbled tops reach down to below eye height.
                { (WallWearKind.Ruined, true, FourCells), new[] { Whole, Whole, Hole(-0.14f, 0.26f) } },
                { (WallWearKind.Ruined, true, ThreeCells), new[] { Hole(-0.21f, 0.21f), Whole } },
                { (WallWearKind.Ruined, false, FourCells), new[] { Whole, Whole, Hole(-0.14f, 0.26f) } },
                { (WallWearKind.Ruined, false, ThreeCells), new[] { Hole(-0.21f, 0.21f), Whole } },
            };

        private readonly bool _isSeeThrough;

        private WallHoleShape(float left, float right, bool isSeeThrough)
        {
            LeftMetres = left;
            RightMetres = right;
            _isSeeThrough = isSeeThrough;
        }

        public float LeftMetres { get; }

        public float RightMetres { get; }

        /// <summary>The hole in a wall model of this many cells, or null when it is whole.</summary>
        public static WallHoleShape Of(WallWear wear, bool isExterior, int cells)
        {
            return Shapes.TryGetValue((wear.Kind, isExterior, cells), out WallHoleShape[] variants) ? variants[wear.Variant % variants.Length] : null;
        }

        /// <summary>
        /// Every hole in one piece of wall, as the wall models that <paramref name="plan"/> picks for it show them. Only
        /// solid wall has holes; openings are open already.
        /// </summary>
        public static IEnumerable<WallHole> In(FloorLayout floor, WallPiece piece, (WallWearPlan Plan, float CellMetres) wear)
        {
            if (floor == null || piece == null || wear.Plan == null)
            {
                throw new ArgumentNullException(floor == null ? nameof(floor) : piece == null ? nameof(piece) : nameof(wear));
            }

            return piece.Kind == WallPieceKind.Solid ? HolesIn(floor, piece, wear) : Array.Empty<WallHole>();
        }

        private static IEnumerable<WallHole> HolesIn(FloorLayout floor, WallPiece piece, (WallWearPlan Plan, float CellMetres) wear)
        {
            int offset = 0;
            foreach (WallRun run in RoomSides.Of(floor, piece))
            {
                foreach (int cells in WallModules.Fill(run.Line.Length))
                {
                    WallWear model = wear.Plan.Of(floor, piece, piece.Line.Part(offset, cells));
                    WallHoleShape shape = Of(model, piece.IsExterior, cells);
                    if (shape != null)
                    {
                        bool isStartAtLeft = piece.IsStartAtLeft != model.IsMirrored;
                        yield return shape.On(offset + (cells * 0.5f), isStartAtLeft, wear.CellMetres);
                    }

                    offset += cells;
                }
            }
        }

        private WallHole On(float middle, bool isStartAtLeft, float cellMetres)
        {
            float left = LeftMetres / cellMetres;
            float right = RightMetres / cellMetres;
            return isStartAtLeft ? new WallHole(middle + left, middle + right, _isSeeThrough) : new WallHole(middle - right, middle - left, _isSeeThrough);
        }

        private static WallHoleShape Hole(float left, float right)
        {
            return new WallHoleShape(left, right, true);
        }

        private static WallHoleShape Bite(float left, float right)
        {
            return new WallHoleShape(left, right, false);
        }
    }
}
