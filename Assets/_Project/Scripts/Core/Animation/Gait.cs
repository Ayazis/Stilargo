using System;

namespace Stilargo.Core.Animation
{
    /// <summary>One looping way of walking: the ground speed its clip covers and how long one loop takes.</summary>
    public readonly struct Gait
    {
        public Gait(float metresPerSecond, float cycleSeconds)
        {
            if (!(metresPerSecond > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(metresPerSecond), metresPerSecond, "Must be positive.");
            }

            if (!(cycleSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(cycleSeconds), cycleSeconds, "Must be positive.");
            }

            MetresPerSecond = metresPerSecond;
            CycleSeconds = cycleSeconds;
        }

        public float MetresPerSecond { get; }

        public float CycleSeconds { get; }

        public float StrideMetres => MetresPerSecond * CycleSeconds;
    }
}
