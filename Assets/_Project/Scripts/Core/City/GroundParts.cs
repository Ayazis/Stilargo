using System;
using System.Collections.Generic;

namespace Stilargo.Core.City
{
    /// <summary>Splits open ground around a building into rectangles, so its cover does not run on under the floor.</summary>
    public static class GroundParts
    {
        /// <summary>At most four rectangles that cover <paramref name="ground"/> without <paramref name="building"/>.</summary>
        public static IReadOnlyList<GroundRect> Around(GroundRect ground, GroundRect building)
        {
            float west = Math.Max(building.MinX, ground.MinX);
            float east = Math.Min(building.MaxX, ground.MaxX);
            float south = Math.Max(building.MinZ, ground.MinZ);
            float north = Math.Min(building.MaxZ, ground.MaxZ);
            if (west >= east || south >= north)
            {
                return new[] { ground };
            }

            var parts = new List<GroundRect>();
            Add(parts, (ground.MinX, ground.MinZ, ground.MaxX, south));
            Add(parts, (ground.MinX, north, ground.MaxX, ground.MaxZ));
            Add(parts, (ground.MinX, south, west, north));
            Add(parts, (east, south, ground.MaxX, north));
            return parts;
        }

        private static void Add(List<GroundRect> parts, (float MinX, float MinZ, float MaxX, float MaxZ) part)
        {
            if (part.MaxX > part.MinX && part.MaxZ > part.MinZ)
            {
                parts.Add(new GroundRect(part.MinX, part.MinZ, part.MaxX, part.MaxZ));
            }
        }
    }
}
