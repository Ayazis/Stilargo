using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// Tunable experience values, loaded from <c>Experience.json</c>. Defaults match the shipped file; every setter validates.
    /// </summary>
    public sealed class ExperienceSettings
    {
        public const int DefaultExperiencePerHit = 10;
        public const int DefaultExperiencePerKill = 30;
        public const int DefaultExperiencePerSighting = 5;
        public const int DefaultExperiencePerRepair = 20;
        public const int DefaultExperiencePerFortification = 25;
        public const int DefaultExperiencePerHeal = 15;
        public const float DefaultLevelUpNoticeSeconds = 4f;
        public const int DefaultMaxLevelUpNotices = 4;

        /// <summary>Total experience needed to reach level 1, 2, 3 and so on, counted from level 0.</summary>
        public static readonly IReadOnlyList<int> DefaultTotalExperiencePerLevel = new[] { 20, 50, 100, 170, 260, 380, 530, 720, 950, 1250 };

        public int ExperiencePerHit { get; private set; } = DefaultExperiencePerHit;

        public int ExperiencePerKill { get; private set; } = DefaultExperiencePerKill;

        public int ExperiencePerSighting { get; private set; } = DefaultExperiencePerSighting;

        public int ExperiencePerRepair { get; private set; } = DefaultExperiencePerRepair;

        public int ExperiencePerFortification { get; private set; } = DefaultExperiencePerFortification;

        public int ExperiencePerHeal { get; private set; } = DefaultExperiencePerHeal;

        /// <summary>Entry <c>i</c> is the total experience to reach level <c>i + 1</c>; strictly increasing.</summary>
        public IReadOnlyList<int> TotalExperiencePerLevel { get; private set; } = DefaultTotalExperiencePerLevel;

        public float LevelUpNoticeSeconds { get; private set; } = DefaultLevelUpNoticeSeconds;

        public int MaxLevelUpNotices { get; private set; } = DefaultMaxLevelUpNotices;

        public ExperienceSettings WithCombatAwards(int perHit, int perKill, int perSighting)
        {
            ExperiencePerHit = RequireNotNegative(perHit, nameof(perHit));
            ExperiencePerKill = RequireNotNegative(perKill, nameof(perKill));
            ExperiencePerSighting = RequireNotNegative(perSighting, nameof(perSighting));
            return this;
        }

        public ExperienceSettings WithSupportAwards(int perRepair, int perFortification, int perHeal)
        {
            ExperiencePerRepair = RequireNotNegative(perRepair, nameof(perRepair));
            ExperiencePerFortification = RequireNotNegative(perFortification, nameof(perFortification));
            ExperiencePerHeal = RequireNotNegative(perHeal, nameof(perHeal));
            return this;
        }

        public ExperienceSettings WithTotalExperiencePerLevel(IEnumerable<int> totals)
        {
            if (totals == null)
            {
                throw new ArgumentNullException(nameof(totals));
            }

            int[] list = totals.ToArray();
            if (list.Length == 0)
            {
                throw new ArgumentException("The level thresholds must not be empty.", nameof(totals));
            }

            int previous = 0;
            foreach (int total in list)
            {
                if (total <= previous)
                {
                    throw new ArgumentException("The level thresholds must be positive and strictly increasing.", nameof(totals));
                }

                previous = total;
            }

            TotalExperiencePerLevel = list;
            return this;
        }

        public ExperienceSettings WithLevelUpNotices(float seconds, int maxShown)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Notice time must be positive and finite.");
            }

            if (maxShown < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxShown), maxShown, "At least one notice must be shown.");
            }

            LevelUpNoticeSeconds = seconds;
            MaxLevelUpNotices = maxShown;
            return this;
        }

        /// <summary>Experience needed to go from <paramref name="level"/> to the next one.</summary>
        public int ExperienceToAdvanceFrom(int level)
        {
            if (level < 0 || level >= TotalExperiencePerLevel.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, $"No threshold above level {level}.");
            }

            int reached = level == 0 ? 0 : TotalExperiencePerLevel[level - 1];
            return TotalExperiencePerLevel[level] - reached;
        }

        private static int RequireNotNegative(int value, string name)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(name, value, "Experience must not be negative.");
            }

            return value;
        }
    }
}
