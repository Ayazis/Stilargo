using System;
using System.Collections.Generic;

namespace Stilargo.Core.Recruitment
{
    /// <summary>
    /// Tunable values for recruiting soldiers, loaded from <c>Recruit.json</c>. Both sides recruit by the same rules.
    /// Defaults match the shipped file; every setter validates.
    /// </summary>
    public sealed class RecruitSettings
    {
        public const float DefaultCooldownSeconds = 8f;
        public const int DefaultMaxLivingUnits = 16;

        public static readonly RecruitTierSettings DefaultRaw = RecruitTierSettings.Uniform(35, new LevelRange(0, 1));
        public static readonly RecruitTierSettings DefaultTrained = RecruitTierSettings.Uniform(60, new LevelRange(2, 4));
        public static readonly RecruitTierSettings DefaultSpecialist = new RecruitTierSettings(120, new LevelRange(1, 3), new LevelRange(6, 7));

        private readonly Dictionary<RecruitTier, RecruitTierSettings> _tiers = new Dictionary<RecruitTier, RecruitTierSettings>
        {
            { RecruitTier.Raw, DefaultRaw },
            { RecruitTier.Trained, DefaultTrained },
            { RecruitTier.Specialist, DefaultSpecialist },
        };

        /// <summary>Seconds after a recruit of any tier before the next one can be trained.</summary>
        public float CooldownSeconds { get; private set; } = DefaultCooldownSeconds;

        /// <summary>No side can have more soldiers alive than this.</summary>
        public int MaxLivingUnits { get; private set; } = DefaultMaxLivingUnits;

        /// <summary>The highest starting level any tier can roll, to check against the soldiers' max level.</summary>
        public int HighestStartingLevel
        {
            get
            {
                int highest = 0;
                foreach (RecruitTierSettings tier in _tiers.Values)
                {
                    highest = Math.Max(highest, tier.HighestLevel);
                }

                return highest;
            }
        }

        public RecruitTierSettings Tier(RecruitTier tier)
        {
            if (!_tiers.TryGetValue(tier, out RecruitTierSettings settings))
            {
                throw new ArgumentOutOfRangeException(nameof(tier), tier, "Unknown recruit tier.");
            }

            return settings;
        }

        public RecruitSettings WithTier(RecruitTier tier, RecruitTierSettings settings)
        {
            Tier(tier);
            _tiers[tier] = settings ?? throw new ArgumentNullException(nameof(settings));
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
