using System;

namespace Stilargo.Core.Interiors.Dressing
{
    /// <summary>The soft daylight that falls into a room through each window, on top of the match's own light.</summary>
    public sealed class WindowGlow
    {
        public const float DefaultLuminanceNits = 4000f;
        public const float DefaultRangeMetres = 4f;
        public const float DefaultTemperatureKelvin = 7000f;

        public WindowGlow(float luminanceNits, float rangeMetres, float temperatureKelvin)
        {
            if (!(luminanceNits >= 0f) || float.IsInfinity(luminanceNits))
            {
                throw new ArgumentOutOfRangeException(nameof(luminanceNits), luminanceNits, "Must be zero (off) or more.");
            }

            if (!(rangeMetres > 0f) || !(temperatureKelvin > 0f) || float.IsInfinity(rangeMetres) || float.IsInfinity(temperatureKelvin))
            {
                throw new ArgumentOutOfRangeException(nameof(rangeMetres), $"Range {rangeMetres} m and temperature {temperatureKelvin} K must be positive.");
            }

            LuminanceNits = luminanceNits;
            RangeMetres = rangeMetres;
            TemperatureKelvin = temperatureKelvin;
        }

        public static WindowGlow Default { get; } = new WindowGlow(DefaultLuminanceNits, DefaultRangeMetres, DefaultTemperatureKelvin);

        public float LuminanceNits { get; }

        public float RangeMetres { get; }

        public float TemperatureKelvin { get; }

        public bool IsOn => LuminanceNits > 0f;
    }
}
