using System;
using System.Collections.Generic;

namespace Stilargo.Core.Soldiers
{
    /// <summary>A soldier's level and experience in every <see cref="Skill"/>. Levels run from 0 to the max level.</summary>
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

        public int LevelOf(Skill skill)
        {
            return _levels[RequireKnown(skill)];
        }

        public int ExperienceOf(Skill skill)
        {
            return _experience[RequireKnown(skill)];
        }

        public void SetLevel(Skill skill, int level)
        {
            if (level < 0 || level > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"Level must be in [0, {MaxLevel}].");
            }

            _levels[RequireKnown(skill)] = level;
        }

        /// <summary>Stores experience only; turning it into levels is step 2's job.</summary>
        public void AddExperience(Skill skill, int points)
        {
            if (points < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(points), points, "Experience points must not be negative.");
            }

            _experience[RequireKnown(skill)] += points;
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
