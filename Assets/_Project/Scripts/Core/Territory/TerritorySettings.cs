using System;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// Tunable values from <c>Territory.json</c>: when blocks link up, what a fully owned block gives and what an
    /// isolated building loses. Validated on every change, so an invalid file fails at startup with a clear message.
    /// </summary>
    public sealed class TerritorySettings
    {
        public const float DefaultBlockLinkGapMetres = 10f;
        public const float DefaultFullBlockDamageMultiplier = 0.75f;
        public const float DefaultFullBlockSightBonusMetres = 6f;
        public const float DefaultIsolatedIncomeMultiplier = 0.5f;

        /// <summary>Two blocks link when no more than this lies between them (one street is 8 m).</summary>
        public float BlockLinkGapMetres { get; private set; } = DefaultBlockLinkGapMetres;

        /// <summary>Damage a house in a fully owned block takes, as a share of the normal damage (0 to 1).</summary>
        public float FullBlockDamageMultiplier { get; private set; } = DefaultFullBlockDamageMultiplier;

        /// <summary>Extra sight for soldiers garrisoned in a house of a fully owned block.</summary>
        public float FullBlockSightBonusMetres { get; private set; } = DefaultFullBlockSightBonusMetres;

        /// <summary>Share of its normal income a building earns while it is cut off from the base (0 to 1).</summary>
        public float IsolatedIncomeMultiplier { get; private set; } = DefaultIsolatedIncomeMultiplier;

        public TerritorySettings WithBlockLinkGap(float metres)
        {
            BlockLinkGapMetres = RequireNonNegative(metres, nameof(metres));
            return this;
        }

        public TerritorySettings WithFullBlockBonus(float damageMultiplier, float sightBonusMetres)
        {
            FullBlockDamageMultiplier = RequireFraction(damageMultiplier, nameof(damageMultiplier));
            FullBlockSightBonusMetres = RequireNonNegative(sightBonusMetres, nameof(sightBonusMetres));
            return this;
        }

        public TerritorySettings WithIsolatedIncome(float multiplier)
        {
            IsolatedIncomeMultiplier = RequireFraction(multiplier, nameof(multiplier));
            return this;
        }

        private static float RequireNonNegative(float value, string name)
        {
            if (!(value >= 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be zero or more and finite.");
            }

            return value;
        }

        private static float RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be between 0 and 1.");
            }

            return value;
        }
    }
}
