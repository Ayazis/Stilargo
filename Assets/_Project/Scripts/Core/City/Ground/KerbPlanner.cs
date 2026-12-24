using System;
using System.Collections.Generic;

namespace Stilargo.Core.City.Ground
{
    /// <summary>
    /// Lays kerbs where a street borders a lawn or a square, one piece per cell, with some pieces lost over the years.
    /// Gardens have walls and houses stand right on the street, so neither gets a kerb.
    /// </summary>
    public sealed class KerbPlanner
    {
        private const float Half = 0.5f;

        // From the plot's cell toward the street.
        private static readonly (int X, int Y, Facing Toward)[] Sides =
        {
            (0, 1, Facing.North), (0, -1, Facing.South), (1, 0, Facing.East), (-1, 0, Facing.West)
        };

        private static readonly HashSet<PlotUse> Kerbed = new HashSet<PlotUse>
        {
            PlotUse.Park, PlotUse.Plaza, PlotUse.Market, PlotUse.Yard
        };

        private readonly float _keptShare;
        private readonly int _variantCount;

        public KerbPlanner(float keptShare, int variantCount)
        {
            Share.Require(keptShare, nameof(keptShare));
            if (variantCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(variantCount), variantCount, "At least one kerb model is needed.");
            }

            _keptShare = keptShare;
            _variantCount = variantCount;
        }

        public List<KerbSpot> Plan(CityLayout layout, int seed)
        {
            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var random = new Random(seed);
            var spots = new List<KerbSpot>();
            foreach (Plot plot in layout.Plots)
            {
                if (!Kerbed.Contains(plot.Use))
                {
                    continue;
                }

                foreach (GridPosition cell in plot.Area.Cells())
                {
                    AddAround(cell, layout, random, spots);
                }
            }

            return spots;
        }

        private void AddAround(GridPosition cell, CityLayout layout, Random random, List<KerbSpot> spots)
        {
            foreach ((int x, int y, Facing toward) in Sides)
            {
                if (!layout.IsRoad(new GridPosition(cell.X + x, cell.Y + y)) || random.NextDouble() >= _keptShare)
                {
                    continue;
                }

                float east = (cell.X + Half + (x * Half)) * layout.CellSize;
                float north = (cell.Y + Half + (y * Half)) * layout.CellSize;
                spots.Add(new KerbSpot(east, north, toward, random.Next(_variantCount)));
            }
        }
    }
}
