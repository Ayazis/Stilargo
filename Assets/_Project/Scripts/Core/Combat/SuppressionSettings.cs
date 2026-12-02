using System;

namespace Stilargo.Core.Combat
{
    /// <summary>
    /// Tunable suppression and cover-seeking values, loaded from <c>Suppression.json</c>. Defaults match the shipped
    /// file; every setter validates. Levels run from 0 (calm) to 1 (pinned down).
    /// </summary>
    public sealed class SuppressionSettings
    {
        public const float DefaultLevelPerNearMiss = 0.1f;
        public const float DefaultLevelPerHit = 0.2f;
        public const float DefaultDecayPerSecond = 0.15f;
        public const float DefaultSuppressedAtLevel = 0.3f;
        public const float DefaultMaxHitChancePenalty = 0.5f;
        public const float DefaultMaxMoveSpeedPenalty = 0.3f;
        public const float DefaultCoverSearchRadiusMetres = 12f;
        public const float DefaultCoverSearchRadiusMetresPerAssaultLevel = 1f;
        public const float DefaultCoverSearchSeconds = 2f;
        public const float DefaultCoverSearchSecondsReductionPerAssaultLevel = 0.15f;
        public const float DefaultMinCoverSearchSeconds = 0.4f;
        public const float DefaultFlankAngleDegrees = 70f;

        private const float MaxFlankAngleDegrees = 180f;

        public float LevelPerNearMiss { get; private set; } = DefaultLevelPerNearMiss;

        public float LevelPerHit { get; private set; } = DefaultLevelPerHit;

        public float DecayPerSecond { get; private set; } = DefaultDecayPerSecond;

        /// <summary>From this level on a unit counts as suppressed and looks for cover.</summary>
        public float SuppressedAtLevel { get; private set; } = DefaultSuppressedAtLevel;

        /// <summary>Share of hit chance lost at full suppression.</summary>
        public float MaxHitChancePenalty { get; private set; } = DefaultMaxHitChancePenalty;

        /// <summary>Share of move speed lost at full suppression; below 1 so a pinned unit can still crawl away.</summary>
        public float MaxMoveSpeedPenalty { get; private set; } = DefaultMaxMoveSpeedPenalty;

        public float CoverSearchRadiusMetres { get; private set; } = DefaultCoverSearchRadiusMetres;

        public float CoverSearchRadiusMetresPerAssaultLevel { get; private set; } = DefaultCoverSearchRadiusMetresPerAssaultLevel;

        /// <summary>How long a suppressed Assault 0 soldier takes to pick cover.</summary>
        public float CoverSearchSeconds { get; private set; } = DefaultCoverSearchSeconds;

        public float CoverSearchSecondsReductionPerAssaultLevel { get; private set; } = DefaultCoverSearchSecondsReductionPerAssaultLevel;

        public float MinCoverSearchSeconds { get; private set; } = DefaultMinCoverSearchSeconds;

        /// <summary>A shooter more than this far off the way a cover point faces flanks it.</summary>
        public float FlankAngleDegrees { get; private set; } = DefaultFlankAngleDegrees;

        public SuppressionSettings WithBuildUp(float perNearMiss, float perHit, float decayPerSecond)
        {
            LevelPerNearMiss = RequireFraction(perNearMiss, nameof(perNearMiss));
            LevelPerHit = RequireFraction(perHit, nameof(perHit));
            DecayPerSecond = RequireNonNegative(decayPerSecond, nameof(decayPerSecond));
            return this;
        }

        public SuppressionSettings WithEffects(float suppressedAtLevel, float maxHitChancePenalty, float maxMoveSpeedPenalty)
        {
            SuppressedAtLevel = RequireFraction(suppressedAtLevel, nameof(suppressedAtLevel));
            MaxHitChancePenalty = RequireFraction(maxHitChancePenalty, nameof(maxHitChancePenalty));
            RequireFraction(maxMoveSpeedPenalty, nameof(maxMoveSpeedPenalty));
            if (maxMoveSpeedPenalty >= 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(maxMoveSpeedPenalty), maxMoveSpeedPenalty, "A pinned unit must still be able to move.");
            }

            MaxMoveSpeedPenalty = maxMoveSpeedPenalty;
            return this;
        }

        public SuppressionSettings WithCoverSearchRadius(float metres, float metresPerAssaultLevel)
        {
            CoverSearchRadiusMetres = RequireNonNegative(metres, nameof(metres));
            CoverSearchRadiusMetresPerAssaultLevel = RequireNonNegative(metresPerAssaultLevel, nameof(metresPerAssaultLevel));
            return this;
        }

        public SuppressionSettings WithCoverSearchTime(float seconds, float reductionPerAssaultLevel, float minSeconds)
        {
            CoverSearchSeconds = RequireNonNegative(seconds, nameof(seconds));
            CoverSearchSecondsReductionPerAssaultLevel = RequireNonNegative(reductionPerAssaultLevel, nameof(reductionPerAssaultLevel));
            MinCoverSearchSeconds = RequireNonNegative(minSeconds, nameof(minSeconds));
            if (minSeconds > seconds)
            {
                throw new ArgumentOutOfRangeException(nameof(minSeconds), minSeconds, "The quickest search must not be slower than the base search.");
            }

            return this;
        }

        public SuppressionSettings WithFlankAngle(float degrees)
        {
            if (!(degrees > 0f && degrees <= MaxFlankAngleDegrees))
            {
                throw new ArgumentOutOfRangeException(nameof(degrees), degrees, "Flank angle must be in (0, 180] degrees.");
            }

            FlankAngleDegrees = degrees;
            return this;
        }

        private static float RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be in [0, 1].");
            }

            return value;
        }

        private static float RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or more and finite.");
            }

            return value;
        }
    }
}
