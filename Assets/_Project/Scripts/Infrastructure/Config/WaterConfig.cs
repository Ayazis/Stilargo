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

        private const int ChannelCount = 3;

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float[] scatteringColorLinear = ChannelsOf(WaterSettings.DefaultScatteringColor);
        [SerializeField] private float[] refractionColorLinear = ChannelsOf(WaterSettings.DefaultRefractionColor);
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

        public static WaterSettings Load()
        {
            return ConfigFile.Read<WaterConfig>(FileName).ToSettings();
        }

        public WaterSettings ToSettings()
        {
            try
            {
                return new WaterSettings()
                    .WithColors(ColorOf(scatteringColorLinear, nameof(scatteringColorLinear)), ColorOf(refractionColorLinear, nameof(refractionColorLinear)))
                    .WithClarity(absorptionDistanceMetres, maxRefractionDistanceMetres)
                    .WithSmoothness(smoothness, farSmoothness)
                    .WithAmbientScattering(ambientScattering)
                    .WithRippleFade(rippleFadeStartMetres, rippleFadeDistanceMetres)
                    .WithTessellation(maxTessellationFactor)
                    .WithCanalAgitation(canalAgitationWindSpeedKilometresPerHour, canalAgitationRepetitionSizeMetres, canalCurrentSpeedKilometresPerHour)
                    .WithRippleWinds(canalRippleWindSpeedKilometresPerHour, pondRippleWindSpeedKilometresPerHour);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }

        private static float[] ChannelsOf(LinearColor color)
        {
            return new[] { color.R, color.G, color.B };
        }

        private static LinearColor ColorOf(float[] channels, string key)
        {
            if (channels == null || channels.Length != ChannelCount)
            {
                throw new ArgumentException($"'{key}' must be an [r, g, b] array of three numbers between 0 and 1.", key);
            }

            return new LinearColor(channels[0], channels[1], channels[2]);
        }
    }
}
