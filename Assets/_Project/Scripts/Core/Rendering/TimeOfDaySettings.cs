using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// How the light moves through a day (<c>Lighting.json</c> → <c>timeOfDay</c>): when the sun rises and sets, how
    /// high it climbs, how it warms and fades near the horizon, and the moonlight that takes over at night.
    /// </summary>
    public sealed class TimeOfDaySettings
    {
        public const float HoursPerDay = 24f;
        public const float DefaultSunriseHour = 6f;
        public const float DefaultSunsetHour = 20f;
        public const float DefaultNoonHeightDegrees = 55f;
        public const float DefaultLowSunHeightDegrees = 15f;
        public const float DefaultHorizonTemperatureKelvin = 2800f;
        public const float DefaultMoonHeightDegrees = 40f;
        public const float DefaultMoonTemperatureKelvin = 9000f;
        public const float DefaultMoonIlluminanceLux = 800f;
        public const float DefaultNightSkyShare = 0.05f;

        /// <summary>From <c>Lighting.json</c>'s defaults; the sun is up from 6:00 to 20:00.</summary>
        public static TimeOfDaySettings Default => new TimeOfDaySettings(DefaultSunriseHour, DefaultSunsetHour);

        public TimeOfDaySettings(float sunriseHour, float sunsetHour)
        {
            if (!(sunriseHour > 0f) || !(sunsetHour > sunriseHour) || !(sunsetHour < HoursPerDay))
            {
                throw new ArgumentException($"The sun must rise after 0:00 and set later, before 24:00, but it rises at {sunriseHour} and sets at {sunsetHour}.");
            }

            SunriseHour = sunriseHour;
            SunsetHour = sunsetHour;
        }

        public float SunriseHour { get; }

        public float SunsetHour { get; }

        public float NoonHeightDegrees { get; private set; } = DefaultNoonHeightDegrees;

        /// <summary>Below this height the sun warms towards <see cref="HorizonTemperatureKelvin"/> and fades.</summary>
        public float LowSunHeightDegrees { get; private set; } = DefaultLowSunHeightDegrees;

        public float HorizonTemperatureKelvin { get; private set; } = DefaultHorizonTemperatureKelvin;

        public float MoonHeightDegrees { get; private set; } = DefaultMoonHeightDegrees;

        public float MoonTemperatureKelvin { get; private set; } = DefaultMoonTemperatureKelvin;

        /// <summary>Far brighter than a real moon (about 0.3 lux), so a night stays playable.</summary>
        public float MoonIlluminanceLux { get; private set; } = DefaultMoonIlluminanceLux;

        /// <summary>How much of an overcast sky's daytime light is left at night.</summary>
        public float NightSkyShare { get; private set; } = DefaultNightSkyShare;

        public TimeOfDaySettings WithNightSky(float share)
        {
            if (!(share > 0f) || share > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(share), share, "Must be above 0 and at most 1.");
            }

            NightSkyShare = share;
            return this;
        }

        public TimeOfDaySettings WithSun(float noonHeightDegrees, float lowSunHeightDegrees, float horizonTemperatureKelvin)
        {
            RequireHeight(noonHeightDegrees, nameof(noonHeightDegrees));
            RequireHeight(lowSunHeightDegrees, nameof(lowSunHeightDegrees));
            LightingPreset.RequireTemperature(horizonTemperatureKelvin, nameof(horizonTemperatureKelvin));
            NoonHeightDegrees = noonHeightDegrees;
            LowSunHeightDegrees = lowSunHeightDegrees;
            HorizonTemperatureKelvin = horizonTemperatureKelvin;
            return this;
        }

        public TimeOfDaySettings WithMoon(float heightDegrees, float temperatureKelvin, float illuminanceLux)
        {
            RequireHeight(heightDegrees, nameof(heightDegrees));
            LightingPreset.RequireTemperature(temperatureKelvin, nameof(temperatureKelvin));
            if (!(illuminanceLux > 0f) || float.IsInfinity(illuminanceLux))
            {
                throw new ArgumentOutOfRangeException(nameof(illuminanceLux), illuminanceLux, "Must be a positive number.");
            }

            MoonHeightDegrees = heightDegrees;
            MoonTemperatureKelvin = temperatureKelvin;
            MoonIlluminanceLux = illuminanceLux;
            return this;
        }

        private static void RequireHeight(float degrees, string name)
        {
            if (!(degrees >= LightingPreset.MinSunPitchDegrees) || degrees > LightingPreset.MaxSunPitchDegrees)
            {
                throw new ArgumentOutOfRangeException(name, degrees,
                    $"Must be between {LightingPreset.MinSunPitchDegrees} and {LightingPreset.MaxSunPitchDegrees} degrees.");
            }
        }
    }
}
