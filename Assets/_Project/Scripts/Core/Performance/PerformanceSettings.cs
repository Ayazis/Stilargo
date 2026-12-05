using System;

namespace Stilargo.Core.Performance
{
    /// <summary>How the on-screen frame rate counter behaves.</summary>
    public sealed class PerformanceSettings
    {
        public const bool DefaultIsFrameRateShown = true;
        public const float DefaultRefreshIntervalSeconds = 0.5f;

        public PerformanceSettings()
            : this(DefaultIsFrameRateShown, DefaultRefreshIntervalSeconds)
        {
        }

        public PerformanceSettings(bool isFrameRateShown, float refreshIntervalSeconds)
        {
            if (!(refreshIntervalSeconds > 0f) || float.IsInfinity(refreshIntervalSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(refreshIntervalSeconds), refreshIntervalSeconds, "refreshIntervalSeconds must be above zero.");
            }

            IsFrameRateShown = isFrameRateShown;
            RefreshIntervalSeconds = refreshIntervalSeconds;
        }

        public bool IsFrameRateShown { get; }

        public float RefreshIntervalSeconds { get; }
    }
}
