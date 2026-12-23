using System;

namespace Stilargo.Core.Rendering
{
    /// <summary>
    /// Works out the light at an hour of the day. The sun rises in the east, passes the south and sets in the west;
    /// near the horizon it warms and fades to moonlight, and the moon follows the same path at night.
    /// </summary>
    public sealed class DayCycle
    {
        // Compass direction the light travels: from the east it shines west (270), at midday north (360), at dusk east (450).
        private const float RiseDirectionDegrees = 270f;
        private const float SweepDegrees = 180f;
        private const float FullTurnDegrees = 360f;

        private readonly TimeOfDaySettings _settings;

        public DayCycle(TimeOfDaySettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public bool IsNight(float hour)
        {
            RequireHour(hour);
            return hour < _settings.SunriseHour || hour >= _settings.SunsetHour;
        }

        /// <summary>The sun (or moon) at <paramref name="hour"/>, given the daytime sun it starts from.</summary>
        public SunLight SunAt(float hour, SunLight daytime)
        {
            if (daytime == null)
            {
                throw new ArgumentNullException(nameof(daytime));
            }

            float height = HeightAt(hour);
            float direction = DirectionAt(hour);
            SunLight light = IsNight(hour)
                ? new SunLight(height, direction, _settings.MoonTemperatureKelvin, _settings.MoonIlluminanceLux)
                : LowerSun(height, direction, daytime);
            return light.WithShadowSoftness(daytime.ShadowSoftness);
        }

        /// <summary>The fill light fades with the sun it stands in for, and is off at night.</summary>
        public FillLight FillAt(float hour, FillLight daytime)
        {
            if (daytime == null)
            {
                throw new ArgumentNullException(nameof(daytime));
            }

            float strength = IsNight(hour) ? 0f : DaylightShare(HeightAt(hour));
            return new FillLight(daytime.IlluminanceLux * strength, daytime.TemperatureKelvin);
        }

        /// <summary>The light of an overcast sky, which dims with the sun behind it but never goes fully dark.</summary>
        public float OvercastSkyLuxAt(float hour, float daytimeLux)
        {
            float share = IsNight(hour) ? 0f : DaylightShare(HeightAt(hour));
            return daytimeLux * Lerp(_settings.NightSkyShare, 1f, share);
        }

        private SunLight LowerSun(float height, float direction, SunLight daytime)
        {
            float share = DaylightShare(height);
            float horizonTemperature = Math.Min(_settings.HorizonTemperatureKelvin, daytime.TemperatureKelvin);
            float horizonIlluminance = Math.Min(_settings.MoonIlluminanceLux, daytime.IlluminanceLux);
            return new SunLight(height, direction, Lerp(horizonTemperature, daytime.TemperatureKelvin, share), Lerp(horizonIlluminance, daytime.IlluminanceLux, share));
        }

        private float HeightAt(float hour)
        {
            float top = IsNight(hour) ? _settings.MoonHeightDegrees : _settings.NoonHeightDegrees;
            float height = top * (float)Math.Sin(Math.PI * PassageAt(hour));
            return Math.Max(LightingPreset.MinSunPitchDegrees, height);
        }

        private float DirectionAt(float hour)
        {
            return (RiseDirectionDegrees + (SweepDegrees * PassageAt(hour))) % FullTurnDegrees;
        }

        // How far the sun, or at night the moon, is along its way across the sky: 0 rising, 1 setting.
        private float PassageAt(float hour)
        {
            float dayLength = _settings.SunsetHour - _settings.SunriseHour;
            if (!IsNight(hour))
            {
                return (hour - _settings.SunriseHour) / dayLength;
            }

            float sinceSunset = (hour - _settings.SunsetHour + TimeOfDaySettings.HoursPerDay) % TimeOfDaySettings.HoursPerDay;
            return sinceSunset / (TimeOfDaySettings.HoursPerDay - dayLength);
        }

        private float DaylightShare(float heightDegrees)
        {
            float share = (heightDegrees - LightingPreset.MinSunPitchDegrees) / _settings.LowSunHeightDegrees;
            float clamped = Math.Max(0f, Math.Min(1f, share));
            return clamped * clamped * (3f - (2f * clamped));
        }

        private static float Lerp(float from, float to, float share)
        {
            return from + ((to - from) * share);
        }

        private static void RequireHour(float hour)
        {
            if (!(hour >= 0f) || !(hour < TimeOfDaySettings.HoursPerDay))
            {
                throw new ArgumentOutOfRangeException(nameof(hour), hour, "Must be from 0 up to 24.");
            }
        }
    }
}
