using System;

namespace Stilargo.Core.Hill
{
    /// <summary>
    /// Tunable values for the hill, loaded from <c>Hill.json</c>. Everything is validated on construction, so an
    /// invalid file fails at startup with a clear message. Positions are world metres, city corner at the origin.
    /// </summary>
    public sealed class HillSettings
    {
        // A road stretch about as far from the player's home as from the rival's start in the default city.
        public const float DefaultCenterXMetres = 143f;
        public const float DefaultCenterZMetres = 128f;
        public const float DefaultRadiusMetres = 6f;
        public const float DefaultHoldDurationSeconds = 180f;

        public HillSettings(float centerXMetres, float centerZMetres, float radiusMetres)
        {
            CenterXMetres = RequireFinite(centerXMetres, nameof(centerXMetres));
            CenterZMetres = RequireFinite(centerZMetres, nameof(centerZMetres));
            RadiusMetres = RequirePositive(radiusMetres, nameof(radiusMetres));
        }

        public static HillSettings Default => new HillSettings(DefaultCenterXMetres, DefaultCenterZMetres, DefaultRadiusMetres)
            .WithHoldDuration(DefaultHoldDurationSeconds);

        public float CenterXMetres { get; }

        public float CenterZMetres { get; }

        public float RadiusMetres { get; }

        public const float DefaultHolderMoneyPerSecond = 1f;
        public const float DefaultSightBonusMetres = 15f;

        /// <summary>
        /// A full hold of the hill; the hill no longer wins the match, but the AI still measures how firmly a side
        /// holds it against this time.
        /// </summary>
        public float HoldDurationSeconds { get; private set; } = DefaultHoldDurationSeconds;

        /// <summary>Money the side that alone holds the hill earns per second.</summary>
        public float HolderMoneyPerSecond { get; private set; } = DefaultHolderMoneyPerSecond;

        /// <summary>Extra sight for every soldier standing on the hill.</summary>
        public float SightBonusMetres { get; private set; } = DefaultSightBonusMetres;

        /// <summary>False once the hill is switched off: no zone in play, no reward, no sight bonus, nobody heads for it.</summary>
        public bool IsEnabled { get; private set; } = true;

        public HillSettings Disable()
        {
            IsEnabled = false;
            return this;
        }

        public HillSettings WithHoldDuration(float seconds)
        {
            HoldDurationSeconds = RequirePositive(seconds, nameof(seconds));
            return this;
        }

        public HillSettings WithReward(float holderMoneyPerSecond, float sightBonusMetres)
        {
            HolderMoneyPerSecond = RequireNonNegative(holderMoneyPerSecond, nameof(holderMoneyPerSecond));
            SightBonusMetres = RequireNonNegative(sightBonusMetres, nameof(sightBonusMetres));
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

        private static float RequireFinite(float value, string name)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be a finite number.");
            }

            return value;
        }

        private static float RequirePositive(float value, string name)
        {
            if (!(value > 0f) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
            }

            return value;
        }
    }
}
