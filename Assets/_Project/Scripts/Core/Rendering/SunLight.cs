using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>The sun of a <see cref="LightingPreset"/>: height above the horizon, compass direction, colour, strength.</summary>
    public sealed class SunLight
    {
        private const float MinShadowSoftness = 0f;
        private const float MaxShadowSoftness = 10f;

        public SunLight(float pitchDegrees, float yawDegrees, float temperatureKelvin, float illuminanceLux)
        {
            if (!(pitchDegrees >= LightingPreset.MinSunPitchDegrees) || pitchDegrees > LightingPreset.MaxSunPitchDegrees)
            {
                throw new ArgumentOutOfRangeException(nameof(pitchDegrees), pitchDegrees,
                    $"Must be between {LightingPreset.MinSunPitchDegrees} and {LightingPreset.MaxSunPitchDegrees} degrees.");
            }

            if (float.IsNaN(yawDegrees) || float.IsInfinity(yawDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(yawDegrees), yawDegrees, "Must be a number.");
            }

            LightingPreset.RequireTemperature(temperatureKelvin, nameof(temperatureKelvin));
            if (!(illuminanceLux > 0f) || float.IsInfinity(illuminanceLux))
            {
                throw new ArgumentOutOfRangeException(nameof(illuminanceLux), illuminanceLux, "Must be a positive number.");
            }

            PitchDegrees = pitchDegrees;
            YawDegrees = yawDegrees;
            TemperatureKelvin = temperatureKelvin;
            IlluminanceLux = illuminanceLux;
        }

        public float PitchDegrees { get; }

        public float YawDegrees { get; }

        public float TemperatureKelvin { get; }

        public float IlluminanceLux { get; }

        /// <summary>HDRP's shadow softness scale; overcast light casts much softer shadows. 1 is HDRP's default.</summary>
        public float ShadowSoftness { get; private set; } = 1f;

        public SunLight WithShadowSoftness(float softness)
        {
            if (!(softness >= MinShadowSoftness) || softness > MaxShadowSoftness)
            {
                throw new ArgumentOutOfRangeException(nameof(softness), softness, $"Must be between {MinShadowSoftness} and {MaxShadowSoftness}.");
            }

            ShadowSoftness = softness;
            return this;
        }
    }
}
