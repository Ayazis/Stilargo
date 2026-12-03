using System;
using Stilargo.Core.Territory;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>landmarks</c> section of <c>Territory.json</c>. Defaults match a new <see cref="LandmarkSettings"/>.</summary>
    [Serializable]
    public sealed class LandmarksEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float churchIncomeBonusFraction = LandmarkSettings.DefaultChurchIncomeBonusFraction;
        [SerializeField] private float schoolIncomeBonusFraction = LandmarkSettings.DefaultSchoolIncomeBonusFraction;
        [SerializeField] private float tavernIncomeBonusFraction = LandmarkSettings.DefaultTavernIncomeBonusFraction;
        [SerializeField] private float churchSightBonusMetres = LandmarkSettings.DefaultChurchSightBonusMetres;
        [SerializeField] private float schoolExperienceMultiplier = LandmarkSettings.DefaultSchoolExperienceMultiplier;
        [SerializeField] private float tavernRecruitCostMultiplier = LandmarkSettings.DefaultTavernRecruitCostMultiplier;

        public LandmarkSettings ToSettings()
        {
            return new LandmarkSettings()
                .WithIncomeBonuses(churchIncomeBonusFraction, schoolIncomeBonusFraction, tavernIncomeBonusFraction)
                .WithPerks(churchSightBonusMetres, schoolExperienceMultiplier, tavernRecruitCostMultiplier);
        }
    }
}
