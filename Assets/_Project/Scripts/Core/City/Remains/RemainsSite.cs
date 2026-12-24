using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.City.Remains
{
    /// <summary>The town remains are planned for: its streets and plots, its canal, and the areas they must stay out of.</summary>
    public sealed class RemainsSite
    {
        public RemainsSite(CityLayout layout, IReadOnlyList<GroundRect> keptClear)
        {
            Layout = layout ?? throw new ArgumentNullException(nameof(layout));
            KeptClear = keptClear ?? throw new ArgumentNullException(nameof(keptClear));
            foreach (Plot plot in layout.Plots)
            {
                foreach (GridPosition cell in plot.Area.Cells())
                {
                    _plotByCell[cell] = plot;
                }
            }
        }

        public CityLayout Layout { get; }

        public IReadOnlyList<GroundRect> KeptClear { get; }

        private const float RoofStepMetres = 0.5f;
        private const float RidgeToleranceMetres = 0.12f;

        private readonly Dictionary<Plot, List<GroundPose>> _ridges = new Dictionary<Plot, List<GroundPose>>();
        private readonly Dictionary<GridPosition, Plot> _plotByCell = new Dictionary<GridPosition, Plot>();
        private IReadOnlyDictionary<GridPosition, Footprint> _wallsByPlot = new Dictionary<GridPosition, Footprint>();

        /// <summary>The canal's water from bank to bank, running east; null for a town without one.</summary>
        public GroundRect? Canal { get; private set; }

        public RemainsSite WithCanal(GroundRect water)
        {
            Canal = water;
            return this;
        }

        /// <summary>
        /// The buildings' real walls, by their plot's minimum corner. Models are not cut to their plots: a corner house
        /// stands well over a metre into the street.
        /// </summary>
        public RemainsSite WithWalls(IReadOnlyDictionary<GridPosition, Footprint> wallsByPlot)
        {
            _wallsByPlot = wallsByPlot ?? throw new ArgumentNullException(nameof(wallsByPlot));
            return this;
        }

        /// <summary>Gives the height of the roof over a point, NaN where there is none, and each building's chimney tops.</summary>
        public RemainsSite WithRoofs(Func<float, float, float> roofHeightAt, IReadOnlyList<GroundPose> chimneyTops)
        {
            RoofHeightAt = roofHeightAt ?? throw new ArgumentNullException(nameof(roofHeightAt));
            ChimneyTops = chimneyTops ?? throw new ArgumentNullException(nameof(chimneyTops));
            return this;
        }

        public Func<float, float, float> RoofHeightAt { get; private set; } = (x, z) => float.NaN;

        public IReadOnlyList<GroundPose> ChimneyTops { get; private set; } = Array.Empty<GroundPose>();

        // Several groups stand on roofs, and looking a roof up is slow, so each ridge is worked out once.
        /// <summary>The points of a building's roof that are about as high as it gets; none without a roof.</summary>
        public IReadOnlyList<GroundPose> RidgeOf(Plot plot)
        {
            if (!_ridges.TryGetValue(plot, out List<GroundPose> ridge))
            {
                List<GroundPose> roof = RoofOf(plot).ToList();
                float top = roof.Count == 0 ? 0f : roof.Max(point => point.HeightMetres);
                ridge = roof.Where(point => point.HeightMetres >= top - RidgeToleranceMetres).ToList();
                _ridges.Add(plot, ridge);
            }

            return ridge;
        }

        private IEnumerable<GroundPose> RoofOf(Plot plot)
        {
            float cell = Layout.CellSize;
            for (float x = plot.Area.Min.X * cell; x <= plot.Area.XMax * cell; x += RoofStepMetres)
            {
                for (float z = plot.Area.Min.Y * cell; z <= plot.Area.YMax * cell; z += RoofStepMetres)
                {
                    float height = RoofHeightAt(x, z);
                    if (!float.IsNaN(height))
                    {
                        yield return new GroundPose(x, z, 0f).RaisedTo(height);
                    }
                }
            }
        }

        /// <summary>The plot a cell belongs to; null for a street.</summary>
        public Plot PlotAt(GridPosition cell)
        {
            return _plotByCell.TryGetValue(cell, out Plot plot) ? plot : null;
        }

        /// <summary>How far the plot's building reaches past its plot on that side, in metres; 0 when it doesn't.</summary>
        public float WallPastPlot(Plot plot, Facing side)
        {
            if (plot == null || !_wallsByPlot.TryGetValue(plot.Area.Min, out Footprint walls))
            {
                return 0f;
            }

            GridRect area = plot.Area;
            float cell = Layout.CellSize;
            switch (side)
            {
                case Facing.North:
                    return Math.Max(0f, walls.MaxZ - (area.YMax * cell));
                case Facing.East:
                    return Math.Max(0f, walls.MaxX - (area.XMax * cell));
                case Facing.South:
                    return Math.Max(0f, (area.Min.Y * cell) - walls.MinZ);
                default:
                    return Math.Max(0f, (area.Min.X * cell) - walls.MinX);
            }
        }
    }
}
