using System;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// Adds experience to a soldier's skill and raises the level whenever enough has been gathered, up to the max level.
    /// Leftover points carry over to the next level.
    /// </summary>
    public sealed class SkillProgression
    {
        private readonly ExperienceSettings _settings;

        public SkillProgression(ExperienceSettings settings, int maxLevel)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            if (settings.TotalExperiencePerLevel.Count < maxLevel)
            {
                throw new ArgumentException(
                    $"There are {settings.TotalExperiencePerLevel.Count} level thresholds, but the max skill level is {maxLevel}.",
                    nameof(settings));
            }
        }

        /// <summary>Raised once for every level gained, with the new level.</summary>
        public event Action<Soldier, Skill, int> LeveledUp;

        public void Award(Soldier soldier, Skill skill, int points)
        {
            if (soldier == null)
            {
                throw new ArgumentNullException(nameof(soldier));
            }

            SkillSet skills = soldier.Skills;
            if (skills.IsMaxed(skill))
            {
                return;
            }

            skills.AddExperience(skill, points);
            while (!skills.IsMaxed(skill) && skills.ExperienceOf(skill) >= _settings.ExperienceToAdvanceFrom(skills.LevelOf(skill)))
            {
                LevelUp(soldier, skill);
            }
        }

        private void LevelUp(Soldier soldier, Skill skill)
        {
            SkillSet skills = soldier.Skills;
            skills.SpendExperience(skill, _settings.ExperienceToAdvanceFrom(skills.LevelOf(skill)));
            int level = skills.LevelOf(skill) + 1;
            skills.SetLevel(skill, level);
            LeveledUp?.Invoke(soldier, skill, level);
        }
    }
}
