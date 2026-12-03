using System;

namespace Stilargo.Core.Animation
{
    /// <summary>
    /// How far the upper body twists towards a target, in degrees, limited so the spine never turns unnaturally.
    /// </summary>
    public readonly struct AimTwist
    {
        private const float HalfTurnDegrees = 180f;
        private const float FullTurnDegrees = 360f;

        public AimTwist(float yawDegrees, float pitchDegrees)
        {
            YawDegrees = yawDegrees;
            PitchDegrees = pitchDegrees;
        }

        public float YawDegrees { get; }

        public float PitchDegrees { get; }

        /// <summary>
        /// The twist towards a target <paramref name="yawDegrees"/> to the side and <paramref name="pitchDegrees"/>
        /// above the body's facing, wrapped to -180..180 and clamped to the limits.
        /// </summary>
        public static AimTwist Towards(float yawDegrees, float pitchDegrees, AimTwistLimits limits)
        {
            float yaw = Clamp(Wrap(yawDegrees), limits.MaxYawDegrees);
            float pitch = Clamp(Wrap(pitchDegrees), limits.MaxPitchDegrees);
            return new AimTwist(yaw, pitch);
        }

        private static float Wrap(float degrees)
        {
            float wrapped = (degrees + HalfTurnDegrees) % FullTurnDegrees;
            if (wrapped < 0f)
            {
                wrapped += FullTurnDegrees;
            }

            return wrapped - HalfTurnDegrees;
        }

        private static float Clamp(float degrees, float limit)
        {
            return Math.Max(-limit, Math.Min(limit, degrees));
        }
    }
}
