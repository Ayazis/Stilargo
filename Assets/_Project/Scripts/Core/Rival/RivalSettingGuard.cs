using System;

namespace Stilargo.Core.Rival
{
    /// <summary>Shared checks for the rival's settings, so every setter fails with the same clear message.</summary>
    internal static class RivalSettingGuard
    {
        public static float Positive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
            }

            return value;
        }

        public static float NotNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or more and finite.");
            }

            return value;
        }

        public static float Fraction(float value, string name)
        {
            if (!(value >= 0f) || value > 1f)
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be between 0 and 1.");
            }

            return value;
        }

        public static int AtLeast(int value, int minimum, string name)
        {
            if (value < minimum)
            {
                throw new ArgumentOutOfRangeException(name, value, $"Must be at least {minimum}.");
            }

            return value;
        }
    }
}
