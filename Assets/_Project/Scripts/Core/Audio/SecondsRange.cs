using System;

namespace Stilargo.Core.Audio
{
    /// <summary>A random wait between two durations.</summary>
    public sealed class SecondsRange
    {
        public SecondsRange(float minSeconds, float maxSeconds)
        {
            if (!(minSeconds > 0f) || !(maxSeconds >= minSeconds) || float.IsInfinity(maxSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(minSeconds), $"Need 0 < min <= max, got {minSeconds} and {maxSeconds}.");
            }

            MinSeconds = minSeconds;
            MaxSeconds = maxSeconds;
        }

        public float MinSeconds { get; }

        public float MaxSeconds { get; }

        /// <summary>The wait for a random number in [0, 1].</summary>
        public float At(float roll)
        {
            return MinSeconds + (MaxSeconds - MinSeconds) * roll;
        }
    }
}
