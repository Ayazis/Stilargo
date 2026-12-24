using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>The light one lamp gives in every direction.</summary>
    public sealed class LampLight
    {
        public const float DefaultRangeMetres = 13f;
        public const float DefaultTemperatureKelvin = 2700f;
        public static readonly LampLight Off = new LampLight(0f, DefaultRangeMetres, DefaultTemperatureKelvin);

        public LampLight(float candela, float rangeMetres, float temperatureKelvin)
        {
            LightingPreset.RequireNonNegative(candela, nameof(candela));
            LightingPreset.RequireTemperature(temperatureKelvin, nameof(temperatureKelvin));
            if (!(rangeMetres > 0f) || float.IsInfinity(rangeMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(rangeMetres), rangeMetres, "Must be a positive number.");
            }

            Candela = candela;
            RangeMetres = rangeMetres;
            TemperatureKelvin = temperatureKelvin;
        }

        public float Candela { get; }

        /// <summary>Beyond this the lamp no longer lights anything.</summary>
        public float RangeMetres { get; }

        public float TemperatureKelvin { get; }

        public bool IsOn => Candela > 0f;
    }
}
