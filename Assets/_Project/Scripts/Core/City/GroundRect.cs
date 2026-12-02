using System;

namespace Stilargo.Core.City
{
    /// <summary>An axis-aligned rectangle on the ground, in metres: X is world X, Z is world Z.</summary>
    public readonly struct GroundRect
    {
        public GroundRect(float minX, float minZ, float maxX, float maxZ)
        {
            if (!(maxX > minX) || !(maxZ > minZ))
            {
                throw new ArgumentException($"A ground rectangle needs max above min, got ({minX}, {minZ}) to ({maxX}, {maxZ}).");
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

        public float CentreX => (MinX + MaxX) * 0.5f;

        public float CentreZ => (MinZ + MaxZ) * 0.5f;

        public bool Contains(float x, float z)
        {
            return x >= MinX && x <= MaxX && z >= MinZ && z <= MaxZ;
        }
    }
}
