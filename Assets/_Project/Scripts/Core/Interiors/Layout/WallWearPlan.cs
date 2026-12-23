using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// Decides where the first house lost its plaster: round two corners of the house, and at most once in every seven
    /// metres of outer or five metres of inner wall. The rest stays calm, because even damage reads as camouflage.
    /// </summary>
    public static class WallWearPlan
    {
        /// <summary>One loss for every stretch of this many cells along an outer wall.</summary>
        public const int OuterCellsPerLoss = 14;

        /// <summary>Closer together indoors: walls are shorter there, and an inner wall is broken on one side only.</summary>
        public const int InnerCellsPerLoss = 10;

        /// <summary>A broken corner keeps the wall next to it calm up to this far from the corner.</summary>
        public const int CornerCells = WallModules.LongestCells * 2;

        // The loss stays this far from both ends of its stretch, so the models holding two losses in a row never touch.
        private const int StretchMarginCells = WallModules.LongestCells;

        /// <summary>The wear of a wall model that stands on <paramref name="module"/>, a part of <paramref name="piece"/>.</summary>
        public static WallWear Of(FloorLayout floor, WallPiece piece, WallLine module)
        {
            if (floor == null || piece == null)
            {
                throw new ArgumentNullException(floor == null ? nameof(floor) : nameof(piece));
            }

            int cornerDistance = piece.IsExterior ? CellsToBrokenCorner(floor.Footprint, module) : int.MaxValue;
            if (cornerDistance == 0)
            {
                bool isAtRightEnd = piece.Outward == Facing.North || piece.Outward == Facing.South;
                return new WallWear(WallWearKind.Corner, 0, isAtRightEnd);
            }

            int wall = WallNumber(floor.Index, module);
            int start = AlongOf(module.Start, module.Axis);
            if (cornerDistance >= CornerCells && HoldsLoss(wall, (start, module.Length), piece.IsExterior ? OuterCellsPerLoss : InnerCellsPerLoss))
            {
                return new WallWear(WallWearKind.Broken, Scatter(wall, start), false);
            }

            // Counting along the wall gives two long models side by side a different variant.
            return new WallWear(WallWearKind.Calm, (start / WallModules.LongestCells) + Scatter(wall, 0), false);
        }

        private static bool HoldsLoss(int wall, (int Start, int Length) cells, int cellsPerLoss)
        {
            int last = cells.Start + cells.Length - 1;
            int choices = cellsPerLoss - (StretchMarginCells * 2);
            for (int stretch = cells.Start / cellsPerLoss; stretch <= last / cellsPerLoss; stretch++)
            {
                int loss = (stretch * cellsPerLoss) + StretchMarginCells + (Scatter(wall, stretch) % choices);
                if (loss >= cells.Start && loss <= last)
                {
                    return true;
                }
            }

            return false;
        }

        // The south-east and north-west corners: opposite each other, so every side of the house shows one.
        private static int CellsToBrokenCorner(GridRect house, WallLine module)
        {
            int toSouthEast = CellsBetween(module, new GridPosition(house.XMax, house.Min.Y));
            int toNorthWest = CellsBetween(module, new GridPosition(house.Min.X, house.YMax));
            return Math.Min(toSouthEast, toNorthWest);
        }

        // From the corner to the near end of the model; a corner of another wall is out of reach.
        private static int CellsBetween(WallLine module, GridPosition corner)
        {
            if (AcrossOf(module.Start, module.Axis) != AcrossOf(corner, module.Axis))
            {
                return int.MaxValue;
            }

            int at = AlongOf(corner, module.Axis);
            return Math.Min(Math.Abs(AlongOf(module.Start, module.Axis) - at), Math.Abs(AlongOf(module.End, module.Axis) - at));
        }

        private static int AlongOf(GridPosition corner, WallAxis axis)
        {
            return axis == WallAxis.AlongX ? corner.X : corner.Y;
        }

        private static int AcrossOf(GridPosition corner, WallAxis axis)
        {
            return axis == WallAxis.AlongX ? corner.Y : corner.X;
        }

        private static int WallNumber(int floorIndex, WallLine module)
        {
            return Scatter(Scatter(floorIndex, (int)module.Axis), AcrossOf(module.Start, module.Axis));
        }

        // System.HashCode differs from run to run; the house must look the same every time.
        private static int Scatter(int first, int second)
        {
            unchecked
            {
                uint mixed = ((uint)first * 73856093u) ^ ((uint)second * 19349663u) ^ 0x9E3779B9u;
                mixed = (mixed ^ (mixed >> 15)) * 2246822519u;
                mixed = (mixed ^ (mixed >> 13)) * 3266489917u;
                return (int)((mixed ^ (mixed >> 16)) & 0xFFFFFFu);
            }
        }
    }
}
