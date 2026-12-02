using System;
using System.Collections.Generic;

namespace Stilargo.Core.City
{
    /// <summary>
    /// Four bands that ring the map just outside its edges, overlapping at the corners. Nothing in them is
    /// walkable, so no path and no destination can take a soldier off the map, whatever sticks out past the edge.
    /// </summary>
    public static class MapEdgeBands
    {
        /// <param name="map">The map, from (0, 0) to its far corner.</param>
        /// <param name="bandMetres">How far each band reaches out from the edge.</param>
        public static IReadOnlyList<GroundRect> Around(GroundRect map, float bandMetres)
        {
            if (!(bandMetres > 0f) || float.IsInfinity(bandMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(bandMetres), bandMetres, "Must be positive and finite.");
            }

            float west = map.MinX - bandMetres;
            float east = map.MaxX + bandMetres;
            return new[]
            {
                new GroundRect(west, map.MinZ - bandMetres, east, map.MinZ),
                new GroundRect(west, map.MaxZ, east, map.MaxZ + bandMetres),
                new GroundRect(west, map.MinZ, map.MinX, map.MaxZ),
                new GroundRect(map.MaxX, map.MinZ, east, map.MaxZ),
            };
        }
    }
}
