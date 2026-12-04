namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The <c>scores</c> section of <c>RivalAi.json</c>: how much the rival wants each strategy when it fully
    /// applies. Each strategy scales its value down when it fits the situation less, so these are the ceilings.
    /// </summary>
    public sealed class RivalScoreSettings
    {
        public const float DefaultScavenge = 0.4f;
        public const float DefaultHoldHill = 0.25f;
        public const float DefaultRaid = 0.6f;
        public const float DefaultConfiscate = 0.55f;
        public const float DefaultClaimHouse = 0.55f;
        public const float DefaultDefendHouse = 0.9f;
        public const float DefaultRegroup = 0.8f;
        public const float DefaultScout = 0.4f;

        public float Scavenge { get; private set; } = DefaultScavenge;

        /// <summary>How much the rival wants to sit on the hill for its income and sight; low, it no longer wins the match.</summary>
        public float HoldHill { get; private set; } = DefaultHoldHill;

        public float Raid { get; private set; } = DefaultRaid;

        public float Confiscate { get; private set; } = DefaultConfiscate;

        public float ClaimHouse { get; private set; } = DefaultClaimHouse;

        public float DefendHouse { get; private set; } = DefaultDefendHouse;

        public float Regroup { get; private set; } = DefaultRegroup;

        public float Scout { get; private set; } = DefaultScout;

        public RivalScoreSettings WithEconomyScores(float scavenge, float claimHouse, float confiscate)
        {
            Scavenge = RivalSettingGuard.NotNegative(scavenge, nameof(scavenge));
            ClaimHouse = RivalSettingGuard.NotNegative(claimHouse, nameof(claimHouse));
            Confiscate = RivalSettingGuard.NotNegative(confiscate, nameof(confiscate));
            return this;
        }

        public RivalScoreSettings WithHillScore(float holdHill)
        {
            HoldHill = RivalSettingGuard.NotNegative(holdHill, nameof(holdHill));
            return this;
        }

        public RivalScoreSettings WithAttackScores(float raid, float scout)
        {
            Raid = RivalSettingGuard.NotNegative(raid, nameof(raid));
            Scout = RivalSettingGuard.NotNegative(scout, nameof(scout));
            return this;
        }

        public RivalScoreSettings WithDefenceScores(float defendHouse, float regroup)
        {
            DefendHouse = RivalSettingGuard.NotNegative(defendHouse, nameof(defendHouse));
            Regroup = RivalSettingGuard.NotNegative(regroup, nameof(regroup));
            return this;
        }
    }
}
