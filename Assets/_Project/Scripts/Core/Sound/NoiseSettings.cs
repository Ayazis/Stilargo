using System;

namespace Stilargo.Core.Sound
{
    /// <summary>Tunable values from <c>Sound.json</c>: how far gunfire carries and how precisely it can be placed.</summary>
    public sealed class NoiseSettings
    {
        public const float DefaultHearingRadiusMetres = 150f;
        public const float DefaultMinErrorMetres = 3f;
        public const float DefaultErrorFractionOfDistance = 0.15f;
        public const float DefaultPulseSeconds = 4f;
        public const float DefaultMergeRadiusMetres = 12f;

        public float HearingRadiusMetres { get; private set; } = DefaultHearingRadiusMetres;

        public float MinErrorMetres { get; private set; } = DefaultMinErrorMetres;

        /// <summary>Share of the listener-to-shot distance added as placement error.</summary>
        public float ErrorFractionOfDistance { get; private set; } = DefaultErrorFractionOfDistance;

        public float PulseSeconds { get; private set; } = DefaultPulseSeconds;

        /// <summary>Shots heard this close to an existing pulse refresh it instead of adding a new one.</summary>
        public float MergeRadiusMetres { get; private set; } = DefaultMergeRadiusMetres;

        public NoiseSettings WithHearingRadius(float metres)
        {
            RequirePositive(metres, nameof(metres));
            HearingRadiusMetres = metres;
            return this;
        }

        public NoiseSettings WithMinError(float metres)
        {
            RequireNonNegative(metres, nameof(metres));
            MinErrorMetres = metres;
            return this;
        }

        public NoiseSettings WithErrorFraction(float fractionOfDistance)
        {
            if (!(fractionOfDistance >= 0f) || fractionOfDistance > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(fractionOfDistance), fractionOfDistance, "Must be between 0 and 1.");
            }

            ErrorFractionOfDistance = fractionOfDistance;
            return this;
        }

        public NoiseSettings WithPulseDuration(float seconds)
        {
            RequirePositive(seconds, nameof(seconds));
            PulseSeconds = seconds;
            return this;
        }

        public NoiseSettings WithMergeRadius(float metres)
        {
            RequireNonNegative(metres, nameof(metres));
            MergeRadiusMetres = metres;
            return this;
        }

        private static void RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a positive number.");
            }
        }

        private static void RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or a positive number.");
            }
        }
    }
}
