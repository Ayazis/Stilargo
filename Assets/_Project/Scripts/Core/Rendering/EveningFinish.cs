using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>The evening's finishing effects.</summary>
    public sealed class EveningFinish
    {
        public const float DefaultBloom = 0.4f;
        public const float DefaultContactShade = 2.5f;
        public const float DefaultVignette = 0.25f;
        public const float MaxContactShade = 4f;
        public static readonly EveningFinish Default = new EveningFinish(DefaultBloom, DefaultContactShade, DefaultVignette);

        public EveningFinish(float bloom, float contactShade, float vignette)
        {
            Bloom = RequireUpTo(1f, bloom, nameof(bloom));
            ContactShade = RequireUpTo(MaxContactShade, contactShade, nameof(contactShade));
            Vignette = RequireUpTo(1f, vignette, nameof(vignette));
        }

        /// <summary>Glow round lamps and windows (0–1).</summary>
        public float Bloom { get; }

        /// <summary>Strength of the shade in corners and under things; replaces the costly bounce light in the dark (0–4).</summary>
        public float ContactShade { get; }

        /// <summary>How much the picture's corners darken (0–1).</summary>
        public float Vignette { get; }

        private static float RequireUpTo(float max, float value, string name)
        {
            if (!(value >= 0f) || value > max)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be between 0 and {max}.");
            }

            return value;
        }
    }
}
