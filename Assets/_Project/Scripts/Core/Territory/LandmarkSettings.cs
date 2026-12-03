using System;

namespace Stilargo.Core.Territory
{
    /// <summary>
    /// What owning a landmark gives its team, from the <c>landmarks</c> section of <c>Territory.json</c>: every owned
    /// landmark raises the income of all the team's houses, and each kind adds its own perk once the team holds one.
    /// </summary>
    public sealed class LandmarkSettings
    {
        public const float DefaultChurchIncomeBonusFraction = 0.05f;
        public const float DefaultSchoolIncomeBonusFraction = 0.05f;
        public const float DefaultTavernIncomeBonusFraction = 0.08f;
        public const float DefaultChurchSightBonusMetres = 4f;
        public const float DefaultSchoolExperienceMultiplier = 1.25f;
        public const float DefaultTavernRecruitCostMultiplier = 0.8f;

        /// <summary>Extra income for all the team's houses per owned church, as a fraction.</summary>
        public float ChurchIncomeBonusFraction { get; private set; } = DefaultChurchIncomeBonusFraction;

        /// <summary>Extra income for all the team's houses per owned school, as a fraction.</summary>
        public float SchoolIncomeBonusFraction { get; private set; } = DefaultSchoolIncomeBonusFraction;

        /// <summary>Extra income for all the team's houses per owned tavern, as a fraction.</summary>
        public float TavernIncomeBonusFraction { get; private set; } = DefaultTavernIncomeBonusFraction;

        /// <summary>Church perk: extra sight for every soldier of the team garrisoned in one of its houses.</summary>
        public float ChurchSightBonusMetres { get; private set; } = DefaultChurchSightBonusMetres;

        /// <summary>School perk: the team's soldiers earn this many times the experience (1 or more).</summary>
        public float SchoolExperienceMultiplier { get; private set; } = DefaultSchoolExperienceMultiplier;

        /// <summary>Tavern perk: recruits cost this share of their normal price (0 to 1).</summary>
        public float TavernRecruitCostMultiplier { get; private set; } = DefaultTavernRecruitCostMultiplier;

        public LandmarkSettings WithIncomeBonuses(float church, float school, float tavern)
        {
            ChurchIncomeBonusFraction = RequireNonNegative(church, nameof(church));
            SchoolIncomeBonusFraction = RequireNonNegative(school, nameof(school));
            TavernIncomeBonusFraction = RequireNonNegative(tavern, nameof(tavern));
            return this;
        }

        public LandmarkSettings WithPerks(float churchSightMetres, float schoolExperienceMultiplier, float tavernRecruitCostMultiplier)
        {
            ChurchSightBonusMetres = RequireNonNegative(churchSightMetres, nameof(churchSightMetres));
            if (!(schoolExperienceMultiplier >= 1f) || float.IsInfinity(schoolExperienceMultiplier))
            {
                throw new ArgumentOutOfRangeException(nameof(schoolExperienceMultiplier), schoolExperienceMultiplier, "Must be 1 or more and finite.");
            }

            if (!(tavernRecruitCostMultiplier >= 0f && tavernRecruitCostMultiplier <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(tavernRecruitCostMultiplier), tavernRecruitCostMultiplier, "Must be between 0 and 1.");
            }

            SchoolExperienceMultiplier = schoolExperienceMultiplier;
            TavernRecruitCostMultiplier = tavernRecruitCostMultiplier;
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
    }
}
