using System;

namespace Stilargo.Core.Recruitment
{
    /// <summary>
    /// Tunable values for recruiting soldiers, loaded from <c>Recruit.json</c>. Both sides recruit by the same rules.
    /// Defaults match the shipped file; every setter validates.
    /// </summary>
    public sealed class RecruitSettings
    {
        public const int DefaultCostMoney = 60;
        public const float DefaultCooldownSeconds = 8f;
        public const int DefaultMaxLivingUnits = 16;

        public int CostMoney { get; private set; } = DefaultCostMoney;

        /// <summary>Seconds after a recruit before the next one can be trained.</summary>
        public float CooldownSeconds { get; private set; } = DefaultCooldownSeconds;

        /// <summary>No side can have more soldiers alive than this.</summary>
        public int MaxLivingUnits { get; private set; } = DefaultMaxLivingUnits;

        public RecruitSettings WithCost(int costMoney)
        {
            if (costMoney <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(costMoney), costMoney, "Cost must be positive.");
            }

            CostMoney = costMoney;
            return this;
        }

        public RecruitSettings WithCooldown(float seconds)
        {
            if (!(seconds >= 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Cooldown must be zero or more and finite.");
            }

            CooldownSeconds = seconds;
            return this;
        }

        public RecruitSettings WithMaxLivingUnits(int units)
        {
            if (units < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(units), units, "The cap must be at least 1.");
            }

            MaxLivingUnits = units;
            return this;
        }
    }
}
