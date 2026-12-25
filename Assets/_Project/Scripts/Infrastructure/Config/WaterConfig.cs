using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>
    /// The shape of <c>Water.json</c>. Defaults match a new <see cref="WaterSettings"/>. Colours are linear
    /// <c>[r, g, b]</c> arrays (0–1), the space HDRP's water works in.
    /// </summary>
    [Serializable]
    public sealed class WaterConfig
    {
        public const string FileName = "Water.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float[] scatteringColorLinear = LinearColorArray.Of(WaterSettings.DefaultScatteringColor);
        [SerializeField] private float[] refractionColorLinear = LinearColorArray.Of(WaterSettings.DefaultRefractionColor);
        [SerializeField] private float absorptionDistanceMetres = WaterSettings.DefaultAbsorptionDistanceMetres;
        [SerializeField] private float maxRefractionDistanceMetres = WaterSettings.DefaultMaxRefractionDistanceMetres;
        [SerializeField] private float smoothness = WaterSettings.DefaultSmoothness;
        [SerializeField] private float farSmoothness = WaterSettings.DefaultFarSmoothness;
        [SerializeField] private float ambientScattering = WaterSettings.DefaultAmbientScattering;
        [SerializeField] private float rippleFadeStartMetres = WaterSettings.DefaultRippleFadeStartMetres;
        [SerializeField] private float rippleFadeDistanceMetres = WaterSettings.DefaultRippleFadeDistanceMetres;
        [SerializeField] private float maxTessellationFactor = WaterSettings.DefaultMaxTessellationFactor;
        [SerializeField] private float canalAgitationWindSpeedKilometresPerHour = WaterSettings.DefaultCanalAgitationWindSpeedKilometresPerHour;
        [SerializeField] private float canalAgitationRepetitionSizeMetres = WaterSettings.DefaultCanalAgitationRepetitionSizeMetres;
        [SerializeField] private float canalCurrentSpeedKilometresPerHour = WaterSettings.DefaultCanalCurrentSpeedKilometresPerHour;
        [SerializeField] private float canalRippleWindSpeedKilometresPerHour = WaterSettings.DefaultCanalRippleWindSpeedKilometresPerHour;
        [SerializeField] private float pondRippleWindSpeedKilometresPerHour = WaterSettings.DefaultPondRippleWindSpeedKilometresPerHour;

        [SerializeField] private bool isCanalMirrored;
        [SerializeField] private int canalMirrorResolutionPercent = CanalMirrorSettings.DefaultResolutionPercent;
        [SerializeField] private float canalMirrorDrawDistanceMetres = CanalMirrorSettings.DefaultDrawDistanceMetres;
        [SerializeField] private float canalMirrorStrength = CanalMirrorSettings.DefaultStrength;
        [SerializeField] private float canalMirrorRippleStrength = CanalMirrorSettings.DefaultRippleStrength;
        [SerializeField] private float[] canalMirrorColorLinear = LinearColorArray.Of(CanalMirrorSettings.DefaultColor);
        [SerializeField] private float canalDuckweedShare = CanalMirrorSettings.DefaultDuckweedShare;
        [SerializeField] private float canalShallowsMetres = CanalMirrorSettings.DefaultShallowsMetres;
        [SerializeField] private float canalSkyContrast = CanalMirrorSettings.DefaultSkyContrast;

        public static WaterSettings Load()
        {
            return ConfigFile.Read<WaterConfig>(FileName).ToSettings();
        }

        public WaterSettings ToSettings()
        {
            try
            {
                return new WaterSettings()
                    .WithColors(LinearColorArray.ToColor(scatteringColorLinear, nameof(scatteringColorLinear)), LinearColorArray.ToColor(refractionColorLinear, nameof(refractionColorLinear)))
                    .WithClarity(absorptionDistanceMetres, maxRefractionDistanceMetres)
                    .WithSmoothness(smoothness, farSmoothness)
                    .WithAmbientScattering(ambientScattering)
                    .WithRippleFade(rippleFadeStartMetres, rippleFadeDistanceMetres)
                    .WithTessellation(maxTessellationFactor)
                    .WithCanalAgitation(canalAgitationWindSpeedKilometresPerHour, canalAgitationRepetitionSizeMetres, canalCurrentSpeedKilometresPerHour)
                    .WithRippleWinds(canalRippleWindSpeedKilometresPerHour, pondRippleWindSpeedKilometresPerHour)
                    .WithCanalMirror(isCanalMirrored ? MirrorOf() : CanalMirrorSettings.Off);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }

        private CanalMirrorSettings MirrorOf()
        {
            return new CanalMirrorSettings(canalMirrorResolutionPercent, canalMirrorDrawDistanceMetres)
                .WithLook(canalMirrorStrength, canalMirrorRippleStrength, LinearColorArray.ToColor(canalMirrorColorLinear, nameof(canalMirrorColorLinear)))
                .WithGrowth(canalDuckweedShare, canalShallowsMetres)
                .WithSkyContrast(canalSkyContrast);
        }
    }
}
