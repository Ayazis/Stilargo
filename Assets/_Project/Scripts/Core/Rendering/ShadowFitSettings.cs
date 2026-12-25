using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Tunable values for fitting the sun's shadows to the view, loaded from <c>Shadows.json</c>. Off, the shadows
    /// always reach the full shadow distance of the rendering settings.
    /// </summary>
    public sealed class ShadowFitSettings
    {
        public const bool DefaultIsViewFitted = true;
        public const float DefaultDistanceStepMetres = 25f;
        public const float DefaultLowestGroundMetres = -3f;
        public const int DefaultLowQualityCascades = 2;
        public const float DefaultLowQualityDistanceMetres = 120f;

        public ShadowFitSettings()
            : this(DefaultIsViewFitted, DefaultDistanceStepMetres, DefaultLowestGroundMetres)
        {
        }

        public ShadowFitSettings(bool isViewFitted, float distanceStepMetres, float lowestGroundMetres)
        {
            if (!(distanceStepMetres > 0f) || float.IsInfinity(distanceStepMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(distanceStepMetres), distanceStepMetres, "Must be a positive number.");
            }

            if (!float.IsFinite(lowestGroundMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(lowestGroundMetres), lowestGroundMetres, "Must be a finite number.");
            }

            IsViewFitted = isViewFitted;
            DistanceStepMetres = distanceStepMetres;
            LowestGroundMetres = lowestGroundMetres;
        }

        public bool IsViewFitted { get; }

        /// <summary>The fitted shadow distance is rounded up to whole steps, so it changes rarely while the camera moves.</summary>
        public float DistanceStepMetres { get; }

        /// <summary>The lowest ground the camera may look at (canal water lies below the streets).</summary>
        public float LowestGroundMetres { get; }

        /// <summary>On low shadow quality the sun's shadows have no more cascades than this.</summary>
        public int LowQualityCascades { get; private set; } = DefaultLowQualityCascades;

        /// <summary>On low shadow quality the sun's shadows end this far from the camera.</summary>
        public float LowQualityDistanceMetres { get; private set; } = DefaultLowQualityDistanceMetres;

        public ShadowFitSettings WithLowQuality(int cascades, float distanceMetres)
        {
            if (cascades < 1 || cascades > ShadowCascades.MaxCount)
            {
                throw new ArgumentOutOfRangeException(nameof(cascades), cascades, $"Must be between 1 and {ShadowCascades.MaxCount}.");
            }

            if (!(distanceMetres > 0f) || float.IsInfinity(distanceMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(distanceMetres), distanceMetres, "Must be a positive number.");
            }

            LowQualityCascades = cascades;
            LowQualityDistanceMetres = distanceMetres;
            return this;
        }

        /// <summary>What a shadow quality leaves of the scene's cascades: each one costs a drawing of all it reaches.</summary>
        public ShadowCascades CascadesOn(ShadowQuality quality, ShadowCascades full)
        {
            if (full == null)
            {
                throw new ArgumentNullException(nameof(full));
            }

            return quality == ShadowQuality.Low ? full.CoveringUpTo(LowQualityDistanceMetres).AtMost(LowQualityCascades) : full;
        }
    }
}
