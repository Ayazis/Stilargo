using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>timeOfDay</c> part of <c>Lighting.json</c>; see <see cref="TimeOfDaySettings"/>.</summary>
    [Serializable]
    public sealed class TimeOfDayEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float sunriseHour = TimeOfDaySettings.DefaultSunriseHour;
        [SerializeField] private float sunsetHour = TimeOfDaySettings.DefaultSunsetHour;
        [SerializeField] private float noonHeightDegrees = TimeOfDaySettings.DefaultNoonHeightDegrees;
        [SerializeField] private float lowSunHeightDegrees = TimeOfDaySettings.DefaultLowSunHeightDegrees;
        [SerializeField] private float horizonTemperatureKelvin = TimeOfDaySettings.DefaultHorizonTemperatureKelvin;
        [SerializeField] private float moonHeightDegrees = TimeOfDaySettings.DefaultMoonHeightDegrees;
        [SerializeField] private float moonTemperatureKelvin = TimeOfDaySettings.DefaultMoonTemperatureKelvin;
        [SerializeField] private float moonIlluminanceLux = TimeOfDaySettings.DefaultMoonIlluminanceLux;
        [SerializeField] private float nightSkyShare = TimeOfDaySettings.DefaultNightSkyShare;

        public TimeOfDaySettings ToSettings()
        {
            return new TimeOfDaySettings(sunriseHour, sunsetHour)
                .WithSun(noonHeightDegrees, lowSunHeightDegrees, horizonTemperatureKelvin)
                .WithMoon(moonHeightDegrees, moonTemperatureKelvin, moonIlluminanceLux)
                .WithNightSky(nightSkyShare);
        }
    }
}
