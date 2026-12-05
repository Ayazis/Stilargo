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
    }
}
