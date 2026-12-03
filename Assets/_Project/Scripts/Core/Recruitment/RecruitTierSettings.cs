using System;

namespace Stilargo.Core.Recruitment
{
    /// <summary>
    /// Price and starting skill levels of one recruit tier. Every skill starts at a random level in the skill range;
    /// a specialist's chosen skill instead starts in the specialty range.
    /// </summary>
    public sealed class RecruitTierSettings
    {
        public RecruitTierSettings(int costMoney, LevelRange skillLevels, LevelRange specialtyLevels)
        {
            if (costMoney <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(costMoney), costMoney, "Cost must be positive.");
            }

            CostMoney = costMoney;
            SkillLevels = skillLevels;
            SpecialtyLevels = specialtyLevels;
        }

        public int CostMoney { get; }

        public LevelRange SkillLevels { get; }

        public LevelRange SpecialtyLevels { get; }

        /// <summary>A tier without a specialty: its specialty range equals the skill range.</summary>
        public static RecruitTierSettings Uniform(int costMoney, LevelRange skillLevels)
        {
            return new RecruitTierSettings(costMoney, skillLevels, skillLevels);
        }

        public int HighestLevel => Math.Max(SkillLevels.Max, SpecialtyLevels.Max);
    }
}
