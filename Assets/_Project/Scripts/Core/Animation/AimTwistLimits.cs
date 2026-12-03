using System;

namespace Stilargo.Core.Animation
{
    /// <summary>The furthest the upper body may twist sideways (yaw) and up or down (pitch), in degrees.</summary>
    public readonly struct AimTwistLimits
    {
        public AimTwistLimits(float maxYawDegrees, float maxPitchDegrees)
        {
            if (maxYawDegrees < 0f || maxPitchDegrees < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxYawDegrees), "Twist limits cannot be negative.");
            }

            MaxYawDegrees = maxYawDegrees;
            MaxPitchDegrees = maxPitchDegrees;
        }

        public float MaxYawDegrees { get; }

        public float MaxPitchDegrees { get; }
    }
}
