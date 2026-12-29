using System;
using System.Linq;

namespace Stilargo.Core.City
{
    /// <summary>Finds the end of a building's front where a side street runs along it.</summary>
    public static class StreetCorner
    {
        private const int Sides = 4;
        private const int ToTheLeft = 1;
        private const int ToTheRight = 3;

        /// <summary>With streets on both sides it is the left end, so that the same town always looks the same.</summary>
        public static FreeCorner Of(Plot plot, CityLayout layout)
        {
            if (plot == null || layout == null)
            {
                throw new ArgumentNullException(plot == null ? nameof(plot) : nameof(layout));
            }

            if (HasStreet(plot, layout, ToTheLeft))
            {
                return FreeCorner.Left;
            }

            return HasStreet(plot, layout, ToTheRight) ? FreeCorner.Right : FreeCorner.None;
        }

        // Someone who looks at the front from the street has the next side, clockwise on the map, on their left.
        private static bool HasStreet(Plot plot, CityLayout layout, int turns)
        {
            var side = (Facing)(((int)plot.Front + turns) % Sides);
            return PlotEdge.Outside(plot.Area, side).Any(layout.IsRoad);
        }
    }
}
