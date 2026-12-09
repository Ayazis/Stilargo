using System;

namespace Stilargo.Core.City
{
    /// <summary>Where a building meets the ground: the outline of its walls on the map, in metres (x east, z north).</summary>
    public readonly struct Footprint
    {
        public Footprint(float minX, float minZ, float maxX, float maxZ)
        {
            if (!(maxX > minX) || !(maxZ > minZ) || float.IsInfinity(minX) || float.IsInfinity(minZ) || float.IsInfinity(maxX) || float.IsInfinity(maxZ))
            {
                throw new ArgumentException($"A footprint needs finite corners with max above min, got ({minX}, {minZ}) to ({maxX}, {maxZ}).");
            }

            MinX = minX;
            MinZ = minZ;
            MaxX = maxX;
            MaxZ = maxZ;
        }

        public float MinX { get; }

        public float MinZ { get; }

        public float MaxX { get; }

        public float MaxZ { get; }

        public float Width => MaxX - MinX;

        public float Depth => MaxZ - MinZ;
    }
}
