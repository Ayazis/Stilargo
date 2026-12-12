using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.City;

namespace Stilargo.Core.Interiors.Layout
{
    /// <summary>Splits a floor slab around a stair hole into at most four rectangles that cover the rest.</summary>
    public static class SlabParts
    {
        public static List<GridRect> Around(GridRect slab, GridRect hole)
        {
            if (!slab.Overlaps(hole))
            {
                return new List<GridRect> { slab };
            }

            int left = Math.Max(hole.Min.X, slab.Min.X);
            int right = Math.Min(hole.XMax, slab.XMax);
            int bottom = Math.Max(hole.Min.Y, slab.Min.Y);
            int top = Math.Min(hole.YMax, slab.YMax);
            var parts = new[]
            {
                (X: slab.Min.X, Y: slab.Min.Y, Width: slab.Width, Height: bottom - slab.Min.Y),
                (X: slab.Min.X, Y: top, Width: slab.Width, Height: slab.YMax - top),
                (X: slab.Min.X, Y: bottom, Width: left - slab.Min.X, Height: top - bottom),
                (X: right, Y: bottom, Width: slab.XMax - right, Height: top - bottom),
            };
            return parts
                .Where(part => part.Width > 0 && part.Height > 0)
                .Select(part => new GridRect(new GridPosition(part.X, part.Y), part.Width, part.Height))
                .ToList();
        }
    }
}
