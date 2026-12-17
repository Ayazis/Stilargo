namespace Stilargo.Core.Fog
{
    /// <summary>A position on the ground plane (world X and Z), free of engine types.</summary>
    public readonly struct WorldPoint
    {
        public WorldPoint(float x, float z)
            : this(x, 0f, z)
        {
        }

        public WorldPoint(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        public float X { get; }

        public float Y { get; }

        public float Z { get; }
    }
}
