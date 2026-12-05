using System;
using Stilargo.Core.Performance;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Performance.json</c>. Defaults match a new <see cref="PerformanceSettings"/>.</summary>
    [Serializable]
    public sealed class PerformanceConfig
    {
        public const string FileName = "Performance.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool isFrameRateShown = PerformanceSettings.DefaultIsFrameRateShown;
        [SerializeField] private float refreshIntervalSeconds = PerformanceSettings.DefaultRefreshIntervalSeconds;

        public static PerformanceSettings Load()
        {
            return ConfigFile.Read<PerformanceConfig>(FileName).ToSettings();
        }

        public PerformanceSettings ToSettings()
        {
            try
            {
                return new PerformanceSettings(isFrameRateShown, refreshIntervalSeconds);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
