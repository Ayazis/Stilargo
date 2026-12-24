using System;
using System.Collections.Generic;

namespace Stilargo.Core.City.Ground
{
    /// <summary>Which <see cref="GroundSurface"/> every city cell has, read from the layout's plots.</summary>
    internal sealed class GroundSurfaces
    {
        private static readonly Dictionary<PlotUse, GroundSurface> SurfaceOf = new Dictionary<PlotUse, GroundSurface>
        {
            { PlotUse.Market, GroundSurface.Paved },
            { PlotUse.Plaza, GroundSurface.Paved },
            { PlotUse.Yard, GroundSurface.Paved },
            { PlotUse.Fountain, GroundSurface.Street },
            { PlotUse.Park, GroundSurface.Green },
            { PlotUse.Garden, GroundSurface.Green },
            { PlotUse.Meadow, GroundSurface.Green },
            { PlotUse.Field, GroundSurface.Green },
            { PlotUse.Orchard, GroundSurface.Green },
            { PlotUse.Water, GroundSurface.Water }
        };

        private readonly GroundSurface[] _cells;
        private readonly CityLayout _layout;

        public GroundSurfaces(CityLayout layout)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _cells = new GroundSurface[layout.Width * layout.Height];
            foreach (Plot plot in layout.Plots)
            {
                GroundSurface surface = SurfaceOf.TryGetValue(plot.Use, out GroundSurface open) ? open : GroundSurface.Built;
                foreach (GridPosition cell in plot.Area.Cells())
                {
                    if (layout.IsInside(cell))
                    {
                        _cells[(cell.Y * layout.Width) + cell.X] = surface;
                    }
                }
            }
        }

        public GroundSurface At(float eastMetres, float northMetres)
        {
            int x = Math.Min(_layout.Width - 1, (int)(eastMetres / _layout.CellSize));
            int y = Math.Min(_layout.Height - 1, (int)(northMetres / _layout.CellSize));
            return _cells[(y * _layout.Width) + x];
        }
    }
}
