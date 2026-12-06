namespace Stilargo.Core.City
{
    /// <summary>
    /// Where one street detail goes: a point on the ground in metres (city corner at the origin), the compass yaw it
    /// faces (0 = north, clockwise), its size, and which variant (decal kind or clutter list index) it is.
    /// </summary>
    public readonly struct StreetDetailSpot
    {
        public StreetDetailSpot(float x, float z, float yawDegrees, float sizeMetres, int variant)
        {
            X = x;
            Z = z;
            YawDegrees = yawDegrees;
            SizeMetres = sizeMetres;
            Variant = variant;
        }

        public float X { get; }

        public float Z { get; }

        public float YawDegrees { get; }

        public float SizeMetres { get; }

        public int Variant { get; }
    }
}
