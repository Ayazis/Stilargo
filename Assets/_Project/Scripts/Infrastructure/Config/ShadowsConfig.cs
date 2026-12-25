using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Shadows.json</c>. Defaults match a new <see cref="ShadowFitSettings"/>.</summary>
    [Serializable]
    public sealed class ShadowsConfig
    {
        public const string FileName = "Shadows.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isViewFitted = ShadowFitSettings.DefaultIsViewFitted;
        [SerializeField] private float distanceStepMetres = ShadowFitSettings.DefaultDistanceStepMetres;
        [SerializeField] private float lowestGroundMetres = ShadowFitSettings.DefaultLowestGroundMetres;
        [SerializeField] private int lowQualityCascades = ShadowFitSettings.DefaultLowQualityCascades;
        [SerializeField] private float lowQualityDistanceMetres = ShadowFitSettings.DefaultLowQualityDistanceMetres;

        public static ShadowFitSettings Load()
        {
            return ConfigFile.Read<ShadowsConfig>(FileName).ToSettings();
        }

        public ShadowFitSettings ToSettings()
        {
            try
            {
                return new ShadowFitSettings(isViewFitted, distanceStepMetres, lowestGroundMetres)
                    .WithLowQuality(lowQualityCascades, lowQualityDistanceMetres);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
