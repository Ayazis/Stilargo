using System;
using Stilargo.Core.Recruitment;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One tier in <c>Recruit.json</c>: its price and starting skill levels.</summary>
    [Serializable]
    public sealed class RecruitTierEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int costMoney;
        [SerializeField] private int skillLevelMin;
        [SerializeField] private int skillLevelMax;
        [SerializeField] private int specialtyLevelMin;
        [SerializeField] private int specialtyLevelMax;

        // JsonUtility needs a parameterless constructor for nested entries; it fills every field from the file.
        public RecruitTierEntry()
            : this(RecruitSettings.DefaultTrained)
        {
        }

        public RecruitTierEntry(RecruitTierSettings defaults)
        {
            costMoney = defaults.CostMoney;
            skillLevelMin = defaults.SkillLevels.Min;
            skillLevelMax = defaults.SkillLevels.Max;
            specialtyLevelMin = defaults.SpecialtyLevels.Min;
            specialtyLevelMax = defaults.SpecialtyLevels.Max;
        }

        public RecruitTierSettings ToSettings(string tierName)
        {
            try
            {
                return new RecruitTierSettings(
                    costMoney,
                    new LevelRange(skillLevelMin, skillLevelMax),
                    new LevelRange(specialtyLevelMin, specialtyLevelMax));
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"tier '{tierName}': {exception.Message}", exception);
            }
        }
    }
}
