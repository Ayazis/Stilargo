using System;
using Stilargo.Core.Combat;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Recruitment
{
    /// <summary>Gives a new recruit the starting skill levels of the tier they were recruited at.</summary>
    public sealed class RecruitOutfitter
    {
        private readonly RecruitSettings _settings;
        private readonly IRandomSource _random;

        public RecruitOutfitter(RecruitSettings settings, IRandomSource random)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public void Outfit(Soldier soldier, RecruitOrder order)
        {
            if (soldier == null)
            {
                throw new ArgumentNullException(nameof(soldier));
            }

            RecruitTierSettings tier = _settings.Tier(order.Tier);
            foreach (Skill skill in SkillSet.All)
            {
                bool isSpecialty = order.IsSpecialist && skill == order.Specialty;
                soldier.Skills.SetLevel(skill, Roll(isSpecialty ? tier.SpecialtyLevels : tier.SkillLevels));
            }
        }

        // NextFloat is in [0, 1), so the offset stays below Count; Math.Min guards against float rounding.
        private int Roll(LevelRange range)
        {
            return range.Min + Math.Min(range.Count - 1, (int)(_random.NextFloat() * range.Count));
        }
    }
}
