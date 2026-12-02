namespace Stilargo.Core.Rival
{
    /// <summary>
    /// The <c>scores</c> section of <c>RivalAi.json</c>: how much the rival wants each strategy when it fully
    /// applies. Each strategy scales its value down when it fits the situation less, so these are the ceilings.
    /// </summary>
    public sealed class RivalScoreSettings
    {
        public const float DefaultScavenge = 0.4f;
        public const float DefaultContestHill = 0.35f;
        public const float DefaultContestHillUrgency = 0.6f;
        public const float DefaultContestHillHolding = 0.5f;
        public const float DefaultContestHillPerMinute = 0.06f;
        public const float DefaultRaid = 0.6f;
        public const float DefaultConfiscate = 0.55f;
        public const float DefaultClaimHouse = 0.7f;
        public const float DefaultDefendHouse = 0.9f;
        public const float DefaultRegroup = 0.8f;
        public const float DefaultScout = 0.4f;

        public float Scavenge { get; private set; } = DefaultScavenge;

        public float ContestHill { get; private set; } = DefaultContestHill;

        /// <summary>Added to the hill's score as either side gets closer to winning by holding it.</summary>
        public float ContestHillUrgency { get; private set; } = DefaultContestHillUrgency;

        /// <summary>Added to the hill's score while this side alone holds it, so it stays to build up its hold.</summary>
        public float ContestHillHolding { get; private set; } = DefaultContestHillHolding;

        /// <summary>Added to the hill's score for every minute of the match, so long stalemates end at the hill.</summary>
        public float ContestHillPerMinute { get; private set; } = DefaultContestHillPerMinute;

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

        public RivalScoreSettings WithHillScores(float contestHill, float contestHillUrgency)
        {
            ContestHill = RivalSettingGuard.NotNegative(contestHill, nameof(contestHill));
            ContestHillUrgency = RivalSettingGuard.NotNegative(contestHillUrgency, nameof(contestHillUrgency));
            return this;
        }

        public RivalScoreSettings WithHillHolding(float contestHillHolding)
        {
            ContestHillHolding = RivalSettingGuard.NotNegative(contestHillHolding, nameof(contestHillHolding));
            return this;
        }

        public RivalScoreSettings WithHillPressure(float contestHillPerMinute)
        {
            ContestHillPerMinute = RivalSettingGuard.NotNegative(contestHillPerMinute, nameof(contestHillPerMinute));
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
