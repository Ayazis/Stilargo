using System;
using System.Collections.Generic;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// A soldier's level and experience in every <see cref="Skill"/>. Levels run from 0 to the max level; experience
    /// counts the points gathered towards the next level. <see cref="SkillProgression"/> turns experience into levels.
    /// </summary>
    public sealed class SkillSet
    {
        private readonly Dictionary<Skill, int> _levels = new Dictionary<Skill, int>();
        private readonly Dictionary<Skill, int> _experience = new Dictionary<Skill, int>();

        public SkillSet(int maxLevel)
        {
            if (maxLevel < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "Max level must be at least 1.");
            }

            MaxLevel = maxLevel;
            foreach (Skill skill in All)
            {
                _levels.Add(skill, 0);
                _experience.Add(skill, 0);
            }
        }

        /// <summary>Every skill, in display order.</summary>
        public static IReadOnlyList<Skill> All { get; } = (Skill[])Enum.GetValues(typeof(Skill));

        public int MaxLevel { get; }

        /// <summary>Goes up whenever a level changes, so a view can tell when to redraw without comparing every skill.</summary>
        public int LevelRevision { get; private set; }

        public int LevelOf(Skill skill)
        {
            return _levels[RequireKnown(skill)];
        }

        public int ExperienceOf(Skill skill)
        {
            return _experience[RequireKnown(skill)];
        }

        public bool IsMaxed(Skill skill)
        {
            return LevelOf(skill) == MaxLevel;
        }

        public void SetLevel(Skill skill, int level)
        {
            if (level < 0 || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be in [0, {MaxLevel}].");
            }

            _levels[RequireKnown(skill)] = level;
            LevelRevision++;
        }

        public void AddExperience(Skill skill, int points)
        {
            RequireNotNegative(points);
            _experience[RequireKnown(skill)] += points;
        }

        /// <summary>Takes points away, for example when they are spent on a level.</summary>
        public void SpendExperience(Skill skill, int points)
        {
            RequireNotNegative(points);
            if (points > ExperienceOf(skill))
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, $"{skill} has only {ExperienceOf(skill)} experience.");
            }

            _experience[skill] -= points;
        }

        private static void RequireNotNegative(int points)
        {
            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "Experience points must not be negative.");
            }
        }

        private Skill RequireKnown(Skill skill)
        {
            if (!_levels.ContainsKey(skill))
            {
                throw new ArgumentOutOfRangeException(nameof(skill), skill, "Unknown skill.");
            }

            return skill;
        }
    }
}
