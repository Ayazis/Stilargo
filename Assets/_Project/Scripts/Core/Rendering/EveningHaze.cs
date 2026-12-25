namespace Stilargo.Core.Rendering
{
    /// <summary>The colour distance fades to in the evening, and how bright it is.</summary>
    public sealed class EveningHaze
    {
        public const float DefaultNits = 17000f;
        public const float DefaultLitAirMetres = 28f;
        public const float DefaultForwardScatter = 0.3f;
        public static readonly LinearColor DefaultColor = new LinearColor(0.133f, 0.168f, 0.275f);
        public static readonly EveningHaze Default = new EveningHaze(DefaultColor, DefaultNits);

        public EveningHaze(LinearColor color, float nits)
        {
            LightingPreset.RequireNonNegative(nits, nameof(nits));
            Color = color;
            Nits = nits;
        }

        public LinearColor Color { get; }

        public float Nits { get; }

        /// <summary>
        /// How far from the camera lamps and beams light the air. Further off the plain haze colour takes over, which is
        /// cheap; the ground lies 35 to 70 m away from the game's camera.
        /// </summary>
        public float LitAirMetres { get; private set; } = DefaultLitAirMetres;

        /// <summary>How much of the light goes on ahead instead of all ways: higher gives brighter shafts towards the light.</summary>
        public float ForwardScatter { get; private set; } = DefaultForwardScatter;

        public EveningHaze WithLitAir(float metres, float forwardScatter)
        {
            if (!(metres > 0f) || float.IsInfinity(metres))
            {
                throw new System.ArgumentOutOfRangeException(nameof(metres), metres, "Must be a positive number.");
            }

            if (!(forwardScatter >= 0f) || forwardScatter >= 1f)
            {
                throw new System.ArgumentOutOfRangeException(nameof(forwardScatter), forwardScatter, "Must be at least 0 and below 1.");
            }

            return new EveningHaze(Color, Nits) { LitAirMetres = metres, ForwardScatter = forwardScatter };
        }
    }
}
