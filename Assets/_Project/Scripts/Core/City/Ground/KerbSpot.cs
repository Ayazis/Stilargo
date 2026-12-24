namespace Stilargo.Core.City.Ground
{
    /// <summary>One cell's length of kerb between a street and the ground beside it.</summary>
    public readonly struct KerbSpot
    {
        public KerbSpot(float eastMetres, float northMetres, Facing towardStreet, int variant)
        {
            EastMetres = eastMetres;
            NorthMetres = northMetres;
            TowardStreet = towardStreet;
            Variant = variant;
        }

        public float EastMetres { get; }

        public float NorthMetres { get; }

        public Facing TowardStreet { get; }

        /// <summary>Index of the model.</summary>
        public int Variant { get; }
    }
}
