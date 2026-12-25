using System;
using Stilargo.Core.Rendering;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Wind.json</c>; see <see cref="WindSettings"/>.</summary>
    [Serializable]
    public sealed class WindConfig
    {
        public const string FileName = "Wind.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isEnabled = true;
        [SerializeField] private float swayDegrees = WindSettings.DefaultSwayDegrees;
        [SerializeField] private float swayPeriodSeconds = WindSettings.DefaultPeriodSeconds;
        [SerializeField] private float swayReachMetres = WindSettings.DefaultSwayReachMetres;
        [SerializeField] private float gustShare = WindSettings.DefaultGustShare;
        [SerializeField] private float gustPeriodSeconds = WindSettings.DefaultGustPeriodSeconds;
        [SerializeField] private float leafFlutterCentimetres = WindSettings.DefaultLeafFlutterCentimetres;
        [SerializeField] private float leafFlutterPeriodSeconds = WindSettings.DefaultLeafFlutterPeriodSeconds;

        public static WindSettings Load()
        {
            return ConfigFile.Read<WindConfig>(FileName).ToSettings();
        }

        public WindSettings ToSettings()
        {
            try
            {
                var settings = new WindSettings()
                    .WithSway(swayDegrees, swayPeriodSeconds)
                    .WithSwayReach(swayReachMetres)
                    .WithGusts(gustShare, gustPeriodSeconds)
                    .WithLeafFlutter(leafFlutterCentimetres, leafFlutterPeriodSeconds);
                return isEnabled ? settings : settings.Disabled();
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
