using System;

namespace Stilargo.Core.City
{
    /// <summary>The house a ruin model was built for. Its open rooms show whatever sticks into them, so it has to fit its plot exactly.</summary>
    public sealed class RuinKind
    {
        private const float SizeToleranceMetres = 0.01f;

        private readonly HouseStyle _style;
        private readonly float _frontageMetres;
        private readonly float _depthMetres;
        private readonly FreeCorner _fallenCorner;
        private int _minStoreys = 1;
        private int _maxStoreys = int.MaxValue;

        /// <param name="sizeMetres">The plot's width along the front and its depth behind it.</param>
        /// <param name="fallenCorner">Where it fell in; only a corner on the street may lie open. None for a house between two others.</param>
        public RuinKind(HouseStyle style, (float Frontage, float Depth) sizeMetres, FreeCorner fallenCorner)
        {
            if (!(sizeMetres.Frontage > 0f) || !(sizeMetres.Depth > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(sizeMetres), sizeMetres, "A plot has a positive width and depth.");
            }

            _style = style;
            _frontageMetres = sizeMetres.Frontage;
            _depthMetres = sizeMetres.Depth;
            _fallenCorner = fallenCorner;
        }

        /// <summary>Only for houses of so many storeys; for any until this is called.</summary>
        public RuinKind ForStoreys(int min, int max)
        {
            if (min < 1 || max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(min), $"Storeys run from at least 1 up, got {min} to {max}.");
            }

            _minStoreys = min;
            _maxStoreys = max;
            return this;
        }

        public bool Fits(Plot plot, CityLayout layout)
        {
            if (plot == null || layout == null)
            {
                throw new ArgumentNullException(plot == null ? nameof(plot) : nameof(layout));
            }

            bool runsAlongX = plot.Front == Facing.North || plot.Front == Facing.South;
            float frontage = (runsAlongX ? plot.Area.Width : plot.Area.Height) * layout.CellSize;
            float depth = (runsAlongX ? plot.Area.Height : plot.Area.Width) * layout.CellSize;
            return plot.Use == PlotUse.House && plot.Style == _style && IsSame(frontage, _frontageMetres) && IsSame(depth, _depthMetres)
                && plot.Storeys >= _minStoreys && plot.Storeys <= _maxStoreys
                && StreetCorner.Of(plot, layout) == _fallenCorner;
        }

        private static bool IsSame(float metres, float otherMetres)
        {
            return Math.Abs(metres - otherMetres) <= SizeToleranceMetres;
        }
    }
}
