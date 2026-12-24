namespace Stilargo.Core.City.Ground
{
    /// <summary>
    /// What covers one point of the ground, each from 0 to 1. Grass lies over soil, soil over paving, and paving over
    /// the street's cobbles, which fill whatever is left.
    /// </summary>
    public readonly struct GroundWear
    {
        public GroundWear(float paving, float soil, float grass)
        {
            Paving = paving;
            Soil = soil;
            Grass = grass;
        }

        public float Paving { get; }

        public float Soil { get; }

        public float Grass { get; }

        /// <summary>Share of the stone, street or square, that still shows.</summary>
        public float BareStone => (1f - Grass) * (1f - Soil);
    }
}
