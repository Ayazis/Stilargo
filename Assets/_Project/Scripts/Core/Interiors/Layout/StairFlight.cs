using System;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>
    /// A straight flight of stairs from one floor up to the next, climbing east along X. People step on at the foot
    /// cell (west of the flight, on the lower floor) and off at the head cell (east of it, on the upper floor). The
    /// flight's cells cannot be crossed sideways, and on the upper floor they are an open hole. A landing of
    /// <see cref="LandingCells"/> at each end, as deep as the flight is wide, stays free of walls and furniture.
    /// </summary>
    public sealed class StairFlight
    {
        public StairFlight(GridRect area, int landingCells)
        {
            if (landingCells < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(landingCells), landingCells, "Stairs need a landing at least one cell long.");
            }

            Area = area;
            LandingCells = landingCells;
        }

        public GridRect Area { get; }

        public int LandingCells { get; }

        /// <summary>Where a climb starts, on the lower floor.</summary>
        public GridPosition Foot => new GridPosition(Area.Min.X - 1, Area.Min.Y);

        /// <summary>Where a climb ends, on the upper floor.</summary>
        public GridPosition Head => new GridPosition(Area.XMax, Area.Min.Y);

        /// <summary>Aim for the middle of the landing so a moving character clears the last step.</summary>
        public GridPosition BottomLanding => new GridPosition(Foot.X - LandingCells / 2, Foot.Y + Area.Height / 2);

        public GridPosition TopLanding => new GridPosition(Head.X + LandingCells / 2, Head.Y + Area.Height / 2);

        /// <summary>The flight with its landings at both ends, which walls and furniture must leave free.</summary>
        public GridRect Clearance => new GridRect(new GridPosition(Area.Min.X - LandingCells, Area.Min.Y), Area.Width + LandingCells + LandingCells, Area.Height);
    }
}
