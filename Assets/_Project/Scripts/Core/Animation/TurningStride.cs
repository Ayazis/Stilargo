using System;
using System.Numerics;

namespace Stilargo.Core.Animation
{
    /// <summary>
    /// How a walker with only a forward stride changes direction: it goes where it faces, so it never glides
    /// backwards or sideways while its body comes round. All vectors lie flat on the ground.
    /// </summary>
    public static class TurningStride
    {
        // Up to here the sideways slip of rounding a corner is too short to see.
        private const float MaxSlipDegrees = 30f;
        private const float DegreesPerRadian = 180f / (float)Math.PI;

        /// <summary>True while the body faces too far from the way it wants to go to simply walk on.</summary>
        public static bool MustTurnFirst(Vector3 facing, Vector3 wantedDirection)
        {
            float lengths = facing.Length() * wantedDirection.Length();
            if (!(lengths > 0f))
            {
                return false;
            }

            float cosine = Math.Max(-1f, Math.Min(1f, Vector3.Dot(facing, wantedDirection) / lengths));
            return (float)Math.Acos(cosine) * DegreesPerRadian > MaxSlipDegrees;
        }

        /// <summary>The part of the velocity a forward stride can carry; moving backwards becomes standing still.</summary>
        public static Vector3 CarriedVelocity(Vector3 facing, Vector3 velocity)
        {
            if (!(facing.LengthSquared() > 0f))
            {
                throw new ArgumentException("Needs a direction.", nameof(facing));
            }

            Vector3 forward = Vector3.Normalize(facing);
            return forward * Math.Max(0f, Vector3.Dot(velocity, forward));
        }
    }
}
