using System;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// How an AI commander likes to play, e.g. aggressive or defensive: multipliers on how much it wants each
    /// strategy, and on the odds it wants before it attacks. 1 keeps the base value from <c>RivalAi.json</c>.
    /// </summary>
    public sealed class AiStyle
    {
        public AiStyle(string name)
        {
            if (string.IsNullOrWhiteSpace(name))
            {
                throw new ArgumentException("A style needs a name.", nameof(name));
            }

            Name = name;
        }

        public string Name { get; }

        public float Scavenge { get; private set; } = 1f;

        public float ContestHill { get; private set; } = 1f;

        public float Raid { get; private set; } = 1f;

        public float Confiscate { get; private set; } = 1f;

        public float ClaimHouse { get; private set; } = 1f;

        public float DefendHouse { get; private set; } = 1f;

        public float Regroup { get; private set; } = 1f;

        public float Scout { get; private set; } = 1f;

        /// <summary>Below 1 the commander attacks at worse odds; above 1 it waits for better ones.</summary>
        public float AttackRatio { get; private set; } = 1f;

        public AiStyle WithEconomy(float scavenge, float claimHouse, float confiscate)
        {
            Scavenge = RivalSettingGuard.NotNegative(scavenge, nameof(scavenge));
            ClaimHouse = RivalSettingGuard.NotNegative(claimHouse, nameof(claimHouse));
            Confiscate = RivalSettingGuard.NotNegative(confiscate, nameof(confiscate));
            return this;
        }

        public AiStyle WithAttack(float raid, float scout, float contestHill)
        {
            Raid = RivalSettingGuard.NotNegative(raid, nameof(raid));
            Scout = RivalSettingGuard.NotNegative(scout, nameof(scout));
            ContestHill = RivalSettingGuard.NotNegative(contestHill, nameof(contestHill));
            return this;
        }

        public AiStyle WithDefence(float defendHouse, float regroup, float attackRatio)
        {
            DefendHouse = RivalSettingGuard.NotNegative(defendHouse, nameof(defendHouse));
            Regroup = RivalSettingGuard.NotNegative(regroup, nameof(regroup));
            AttackRatio = RivalSettingGuard.Positive(attackRatio, nameof(attackRatio));
            return this;
        }

        /// <summary>The base scores with this style's multipliers applied; the base stays as it was.</summary>
        public RivalScoreSettings Apply(RivalScoreSettings scores)
        {
            if (scores == null)
            {
                throw new ArgumentNullException(nameof(scores));
            }

            return new RivalScoreSettings()
                .WithEconomyScores(scores.Scavenge * Scavenge, scores.ClaimHouse * ClaimHouse, scores.Confiscate * Confiscate)
                .WithHillScores(scores.ContestHill * ContestHill, scores.ContestHillUrgency * ContestHill)
                .WithHillHolding(scores.ContestHillHolding * ContestHill)
                .WithHillPressure(scores.ContestHillPerMinute * ContestHill)
                .WithAttackScores(scores.Raid * Raid, scores.Scout * Scout)
                .WithDefenceScores(scores.DefendHouse * DefendHouse, scores.Regroup * Regroup);
        }
    }
}
