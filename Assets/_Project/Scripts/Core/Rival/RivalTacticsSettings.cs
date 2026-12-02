namespace Stilargo.Core.Rival
{
    /// <summary>The <c>tactics</c> section of <c>RivalAi.json</c>: how single rival units fight.</summary>
    public sealed class RivalTacticsSettings
    {
        public const float DefaultRetreatBelowHealthFraction = 0.3f;
        public const float DefaultCoverSearchRadiusMetres = 10f;
        public const float DefaultLastStandHillProgress = 0.6f;

        /// <summary>A unit this badly hurt falls back home and guards it instead of joining the next attack.</summary>
        public float RetreatBelowHealthFraction { get; private set; } = DefaultRetreatBelowHealthFraction;

        /// <summary>When attacking, a unit looks for free cover this close to its objective before standing in the open.</summary>
        public float CoverSearchRadiusMetres { get; private set; } = DefaultCoverSearchRadiusMetres;

        public RivalTacticsSettings WithRetreat(float belowHealthFraction)
        {
            RetreatBelowHealthFraction = RivalSettingGuard.Fraction(belowHealthFraction, nameof(belowHealthFraction));
            return this;
        }

        /// <summary>
        /// Once either side has held the hill for this share of the hold duration, the wounded rejoin for a last
        /// stand, since the match is decided there.
        /// </summary>
        public float LastStandHillProgress { get; private set; } = DefaultLastStandHillProgress;

        public RivalTacticsSettings WithLastStand(float hillProgress)
        {
            LastStandHillProgress = RivalSettingGuard.Fraction(hillProgress, nameof(hillProgress));
            return this;
        }

        public RivalTacticsSettings WithCoverSearch(float radiusMetres)
        {
            CoverSearchRadiusMetres = RivalSettingGuard.NotNegative(radiusMetres, nameof(radiusMetres));
            return this;
        }
    }
}
