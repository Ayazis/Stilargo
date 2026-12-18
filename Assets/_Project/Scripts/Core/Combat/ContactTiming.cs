using System;

namespace Stilargo.Core.Combat
{
    /// <summary>Normalized points of maximum forward reach, sampled on the retargeted clips.</summary>
    public static class ContactTiming
    {
        public const float PunchSeconds = 0.52f;
        public const float SlashSeconds = 0.68f;
        public const float ThrowSeconds = 0.72f;
        public const float PunchPhase = 0.25f;
        public const float SlashPhase = 0.4f;
        public const float MutantPhase = 0.425f;
        public const float ThrowRelease = 0.63f;
        private const float MinimumSwingSeconds = 0.65f;
        private const float MaximumSwingSeconds = 2.5f;

        public static float MutantSwing(float interval)
        {
            return Math.Clamp(interval, MinimumSwingSeconds, MaximumSwingSeconds);
        }
    }
}
