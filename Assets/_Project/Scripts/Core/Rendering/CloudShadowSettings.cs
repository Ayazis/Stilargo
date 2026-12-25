using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>Soft shadows of clouds that drift over the town, loaded from <c>CloudShadows.json</c>.</summary>
    public sealed class CloudShadowSettings
    {
        public const float DefaultDarkestShare = 0.35f;
        public const float DefaultSizeMetres = 150f;
        public const float DefaultDriftMetresPerSecond = 2.5f;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>How much of the sun or moon a cloud takes away in its middle.</summary>
        public float DarkestShare { get; private set; } = DefaultDarkestShare;

        /// <summary>The distance after which the pattern of clouds repeats.</summary>
        public float SizeMetres { get; private set; } = DefaultSizeMetres;

        public float DriftMetresPerSecond { get; private set; } = DefaultDriftMetresPerSecond;

        public CloudShadowSettings Enabled(bool isEnabled)
        {
            IsEnabled = isEnabled;
            return this;
        }

        public CloudShadowSettings With(float darkestShare, float sizeMetres, float driftMetresPerSecond)
        {
            if (!(darkestShare >= 0f) || darkestShare > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(darkestShare), darkestShare, "Must be between 0 and 1.");
            }

            if (!(sizeMetres > 0f) || float.IsInfinity(sizeMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(sizeMetres), sizeMetres, "Must be a positive number.");
            }

            LightingPreset.RequireNonNegative(driftMetresPerSecond, nameof(driftMetresPerSecond));
            DarkestShare = darkestShare;
            SizeMetres = sizeMetres;
            DriftMetresPerSecond = driftMetresPerSecond;
            return this;
        }
    }
}
