using System;

namespace Stilargo.Core.Selection
{
    /// <summary>Tunable numbers for the white outline under the pointer and the white flash on selection.</summary>
    public sealed class HighlightSettings
    {
        public const float DefaultOutlineWidthPixels = 2f;
        public const float DefaultOutlineOpacity = 0.9f;
        public const float DefaultBrightness = 1.6f;
        public const float DefaultFlashSeconds = 0.35f;
        public const float DefaultFlashPeakOpacity = 0.45f;

        public const float DefaultPointerPaddingMetres = 0.1f;

        private const float MaxOutlineWidthPixels = 8f;

        /// <summary>How thick the outline is, in screen pixels at render resolution.</summary>
        public float OutlineWidthPixels { get; private set; } = DefaultOutlineWidthPixels;

        /// <summary>How opaque the outline is, 0 to 1.</summary>
        public float OutlineOpacity { get; private set; } = DefaultOutlineOpacity;

        /// <summary>How bright the white is before tone mapping; 1 ends up slightly grey on screen.</summary>
        public float Brightness { get; private set; } = DefaultBrightness;

        /// <summary>How long the white flash on a newly selected object lasts.</summary>
        public float FlashSeconds { get; private set; } = DefaultFlashSeconds;

        /// <summary>How white the object turns at the start of the flash, 0 to 1.</summary>
        public float FlashPeakOpacity { get; private set; } = DefaultFlashPeakOpacity;

        /// <summary>How far beside a door or container the pointer still counts as on it, so thin leaves are easy to hit.</summary>
        public float PointerPaddingMetres { get; private set; } = DefaultPointerPaddingMetres;

        public HighlightSettings WithPointerPadding(float metres)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, "Must be zero or more and finite.");
            }

            PointerPaddingMetres = metres;
            return this;
        }

        public HighlightSettings WithOutline(float widthPixels, float opacity, float brightness)
        {
            if (!(widthPixels >= 1f && widthPixels <= MaxOutlineWidthPixels))
            {
                throw new ArgumentOutOfRangeException(nameof(widthPixels), widthPixels, $"Outline width must be in [1, {MaxOutlineWidthPixels}] pixels.");
            }

            OutlineWidthPixels = widthPixels;
            OutlineOpacity = RequireFraction(opacity, nameof(opacity));
            Brightness = RequirePositive(brightness, nameof(brightness));
            return this;
        }

        public HighlightSettings WithFlash(float seconds, float peakOpacity)
        {
            FlashSeconds = RequirePositive(seconds, nameof(seconds));
            FlashPeakOpacity = RequireFraction(peakOpacity, nameof(peakOpacity));
            return this;
        }

        private static float RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be in [0, 1].");
            }

            return value;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }

            return value;
        }
    }
}
