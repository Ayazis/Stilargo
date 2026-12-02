using System;

namespace Stilargo.Core.Healing
{
    /// <summary>Tunable values from <c>Healing.json</c>: how fast soldiers recover inside their own houses.</summary>
    public sealed class HealingSettings
    {
        public const float DefaultHouseHealFractionPerSecond = 0.03f;

        /// <summary>Share of its maximum health a soldier regains per second while garrisoned in a house its side owns.</summary>
        public float HouseHealFractionPerSecond { get; private set; } = DefaultHouseHealFractionPerSecond;

        public HealingSettings WithHouseHealing(float fractionPerSecond)
        {
            if (!(fractionPerSecond >= 0f) || fractionPerSecond > 1f)
            {
                throw new ArgumentOutOfRangeException(nameof(fractionPerSecond), fractionPerSecond, "Must be between 0 and 1.");
            }

            HouseHealFractionPerSecond = fractionPerSecond;
            return this;
        }
    }
}
