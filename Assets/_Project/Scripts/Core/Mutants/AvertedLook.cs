using System;
using System.Numerics;

namespace Stilargo.Core.Mutants
{
    /// <summary>
    /// How a lured mutant turns and looks round without its view passing over the soldier who lured it. Directions are in
    /// degrees clockwise from north (Z).
    /// </summary>
    public sealed class AvertedLook
    {
        private const float HalfTurn = 180f;
        private const float FullTurn = 360f;

        // Off the edge of its view, so the soldier isn't caught in the corner of its eye.
        private const float MarginDegrees = 15f;
        private const float WidestSwingDegrees = 90f;

        private readonly float _swingDegrees;
        private readonly float _secondsPerSwing;

        /// <param name="viewAngleDegrees">How wide the mutant sees.</param>
        /// <param name="secondsPerSwing">How long it takes to look to one side, to the other and back.</param>
        public AvertedLook(float viewAngleDegrees, float secondsPerSwing)
        {
            _secondsPerSwing = secondsPerSwing > 0f
                ? secondsPerSwing
                : throw new ArgumentOutOfRangeException(nameof(secondsPerSwing), secondsPerSwing, "Must be positive.");
            _swingDegrees = Math.Clamp(HalfTurn - (viewAngleDegrees / 2f) - MarginDegrees, 0f, WidestSwingDegrees);
        }

        public static float BearingOf(Vector3 direction)
        {
            return MathF.Atan2(direction.X, direction.Z) * HalfTurn / MathF.PI;
        }

        /// <summary>
        /// Turns from <paramref name="facing"/> towards <paramref name="goal"/>, the long way round when the short one leads
        /// past <paramref name="avoided"/>.
        /// </summary>
        public static float Turn(float facing, float goal, float avoided, float maxStepDegrees)
        {
            float way = Wrapped(goal - facing);
            float toAvoided = Wrapped(avoided - facing);
            bool leadsPast = way * toAvoided > 0f && Math.Abs(toAvoided) < Math.Abs(way);
            if (leadsPast)
            {
                way -= Math.Sign(way) * FullTurn;
            }

            return facing + Math.Clamp(way, -maxStepDegrees, maxStepDegrees);
        }

        /// <summary>Where to look after looking round for <paramref name="seconds"/>: from side to side, with its back to the soldier.</summary>
        public float BearingAt(float seconds, float towardsSoldier)
        {
            return towardsSoldier + HalfTurn + (_swingDegrees * MathF.Sin(2f * MathF.PI * seconds / _secondsPerSwing));
        }

        private static float Wrapped(float degrees)
        {
            float turned = ((degrees % FullTurn) + FullTurn) % FullTurn;
            return turned > HalfTurn ? turned - FullTurn : turned;
        }
    }
}
