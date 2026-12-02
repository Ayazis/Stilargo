using System;
using Stilargo.Core.Combat;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Suppression.json</c>. Defaults match a new <see cref="SuppressionSettings"/>.</summary>
    [Serializable]
    public sealed class SuppressionConfig
    {
        public const string FileName = "Suppression.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float levelPerNearMiss = SuppressionSettings.DefaultLevelPerNearMiss;
        [SerializeField] private float levelPerHit = SuppressionSettings.DefaultLevelPerHit;
        [SerializeField] private float decayPerSecond = SuppressionSettings.DefaultDecayPerSecond;
        [SerializeField] private float suppressedAtLevel = SuppressionSettings.DefaultSuppressedAtLevel;
        [SerializeField] private float maxHitChancePenalty = SuppressionSettings.DefaultMaxHitChancePenalty;
        [SerializeField] private float maxMoveSpeedPenalty = SuppressionSettings.DefaultMaxMoveSpeedPenalty;
        [SerializeField] private float coverSearchRadiusMetres = SuppressionSettings.DefaultCoverSearchRadiusMetres;
        [SerializeField] private float coverSearchRadiusMetresPerAssaultLevel = SuppressionSettings.DefaultCoverSearchRadiusMetresPerAssaultLevel;
        [SerializeField] private float coverSearchSeconds = SuppressionSettings.DefaultCoverSearchSeconds;
        [SerializeField] private float coverSearchSecondsReductionPerAssaultLevel = SuppressionSettings.DefaultCoverSearchSecondsReductionPerAssaultLevel;
        [SerializeField] private float minCoverSearchSeconds = SuppressionSettings.DefaultMinCoverSearchSeconds;
        [SerializeField] private float flankAngleDegrees = SuppressionSettings.DefaultFlankAngleDegrees;

        public static SuppressionSettings Load()
        {
            return ConfigFile.Read<SuppressionConfig>(FileName).ToSettings();
        }

        public SuppressionSettings ToSettings()
        {
            try
            {
                return new SuppressionSettings()
                    .WithBuildUp(levelPerNearMiss, levelPerHit, decayPerSecond)
                    .WithEffects(suppressedAtLevel, maxHitChancePenalty, maxMoveSpeedPenalty)
                    .WithCoverSearchRadius(coverSearchRadiusMetres, coverSearchRadiusMetresPerAssaultLevel)
                    .WithCoverSearchTime(coverSearchSeconds, coverSearchSecondsReductionPerAssaultLevel, minCoverSearchSeconds)
                    .WithFlankAngle(flankAngleDegrees);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
