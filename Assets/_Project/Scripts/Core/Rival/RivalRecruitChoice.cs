using System;
using System.Collections.Generic;
using System.Linq;
using Stilargo.Core.Recruitment;
using Stilargo.Core.Soldiers;

namespace Stilargo.Core.Rival
{
    /// <summary>
    /// Picks which tier the rival recruits, by what its squad lacks: a specialist in the skill it needs most when it can
    /// afford one, else a trained soldier, else, only while the squad is below its target size, a raw recruit.
    /// </summary>
    public sealed class RivalRecruitChoice
    {
        private readonly Barracks _barracks;

        public RivalRecruitChoice(Barracks barracks)
        {
            _barracks = barracks ?? throw new ArgumentNullException(nameof(barracks));
        }

        public Barracks Barracks => _barracks;

        /// <summary>
        /// The skill the squad needs most: Medical without a medic, then Recon without a scout, else whichever of
        /// Marksmanship and Assault its best soldier is weaker in.
        /// </summary>
        public static Skill NeededSkill(IEnumerable<IRivalUnit> squad, int specialistLevel)
        {
            if (squad == null)
            {
                throw new ArgumentNullException(nameof(squad));
            }

            SkillSet[] skills = squad.Where(unit => unit.IsAlive && unit.Skills != null).Select(unit => unit.Skills).ToArray();
            if (Best(skills, Skill.Medical) < specialistLevel)
            {
                return Skill.Medical;
            }

            if (Best(skills, Skill.Recon) < specialistLevel)
            {
                return Skill.Recon;
            }

            return Best(skills, Skill.Assault) < Best(skills, Skill.Marksmanship) ? Skill.Assault : Skill.Marksmanship;
        }

        public RecruitResult TryRecruit(RivalWorld world)
        {
            if (world == null)
            {
                throw new ArgumentNullException(nameof(world));
            }

            RivalEconomySettings economy = world.Settings.Economy;
            RecruitOrder specialist = RecruitOrder.Specialist(NeededSkill(world.Squad.Units, economy.SpecialistSkillLevel));
            if (_barracks.Check(specialist) == RecruitResult.Recruited)
            {
                return _barracks.TryRecruit(specialist);
            }

            if (_barracks.Check(RecruitOrder.Trained) == RecruitResult.Recruited)
            {
                return _barracks.TryRecruit(RecruitOrder.Trained);
            }

            // Raw recruits only fill gaps; with a full squad the rival saves up for better soldiers.
            return _barracks.LivingUnits < economy.TargetSquadSize
                ? _barracks.TryRecruit(RecruitOrder.Raw)
                : RecruitResult.CannotAfford;
        }

        private static int Best(IEnumerable<SkillSet> skills, Skill skill)
        {
            return skills.Select(set => set.LevelOf(skill)).DefaultIfEmpty(0).Max();
        }
    }
}
