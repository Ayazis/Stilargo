using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>The colour grade of a <see cref="LightingPreset"/>: how colourful, how contrasty and how warm the picture is,
    /// and how much of the golden-hour tint it carries.</summary>
    public sealed class ColorGrade
    {
        public const float DefaultSaturationPercent = 5f;
        public const float DefaultContrastPercent = 12f;
        public const float DefaultWarmthPercent = 0f;
        public const float DefaultGoldenTintPercent = 100f;
        public const float MaxPercent = 100f;

        /// <summary>The grade of the scene's own volume profile.</summary>
        public static readonly ColorGrade Default = new ColorGrade(DefaultSaturationPercent, DefaultContrastPercent, DefaultWarmthPercent);

        public ColorGrade(float saturationPercent, float contrastPercent, float warmthPercent)
        {
            SaturationPercent = RequirePercent(saturationPercent, nameof(saturationPercent));
            ContrastPercent = RequirePercent(contrastPercent, nameof(contrastPercent));
            WarmthPercent = RequirePercent(warmthPercent, nameof(warmthPercent));
        }

        /// <summary>-100 is black and white, 0 leaves the colours alone.</summary>
        public float SaturationPercent { get; }

        public float ContrastPercent { get; }

        /// <summary>White balance: below 0 is bluer, above 0 more orange.</summary>
        public float WarmthPercent { get; }

        /// <summary>Strength of the warm highlights and blue shadows made for golden hour; 0 is neutral.</summary>
        public float GoldenTintPercent { get; private set; } = DefaultGoldenTintPercent;

        /// <summary>The same grade with another golden tint; this one stays as it is, because <see cref="Default"/> is shared.</summary>
        public ColorGrade WithGoldenTint(float percent)
        {
            if (!(percent >= 0f) || percent > MaxPercent)
            {
                throw new ArgumentOutOfRangeException(nameof(percent), percent, $"Must be between 0 and {MaxPercent}.");
            }

            return new ColorGrade(SaturationPercent, ContrastPercent, WarmthPercent) { GoldenTintPercent = percent };
        }

        private static float RequirePercent(float value, string name)
        {
            if (!(Math.Abs(value) <= MaxPercent))
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be between -{MaxPercent} and {MaxPercent}.");
            }

            return value;
        }
    }
}
