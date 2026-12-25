using System;

namespace Stilargo.Core.Difficulties
{
    /// <summary>
    /// One difficulty from <c>Difficulty.json</c>. Its numbers multiply what the other config files say, so 1 leaves a value
    /// as it is and tuning those files moves every difficulty along.
    /// </summary>
    public sealed class DifficultyLevel
    {
        private const float Unchanged = 1f;

        public DifficultyLevel(string name, string description)
        {
            Name = string.IsNullOrWhiteSpace(name) ? throw new ArgumentException("Every difficulty needs a name.", nameof(name)) : name;
            Description = description ?? string.Empty;
        }

        public string Name { get; }

        /// <summary>One line for the settings menu.</summary>
        public string Description { get; }

        /// <summary>How long a mutant needs to notice someone it can see, or a light on it.</summary>
        public float NoticeTimeMultiplier { get; private set; } = Unchanged;

        public float SightRangeMultiplier { get; private set; } = Unchanged;

        /// <summary>How long a lured mutant stays distracted, its back turned included.</summary>
        public float DistractionTimeMultiplier { get; private set; } = Unchanged;

        public float MutantDamageMultiplier { get; private set; } = Unchanged;

        /// <summary>How long the companion lasts without medicine.</summary>
        public float CompanionTimeMultiplier { get; private set; } = Unchanged;

        /// <summary>Added to each wave of the siege; negative for fewer.</summary>
        public int ExtraMutantsPerWave { get; private set; }

        /// <summary>God mode: nothing can hurt the player's soldiers.</summary>
        public bool IsPlayerInvulnerable { get; private set; }

        /// <summary>True when the companion waits for medicine without getting worse.</summary>
        public bool IsCompanionStable { get; private set; }

        public DifficultyLevel WithInvulnerablePlayer()
        {
            IsPlayerInvulnerable = true;
            return this;
        }

        public DifficultyLevel WithStableCompanion()
        {
            IsCompanionStable = true;
            return this;
        }

        public DifficultyLevel WithSenses(float noticeTimeMultiplier, float sightRangeMultiplier, float distractionTimeMultiplier)
        {
            NoticeTimeMultiplier = RequirePositive(noticeTimeMultiplier, nameof(noticeTimeMultiplier));
            SightRangeMultiplier = RequirePositive(sightRangeMultiplier, nameof(sightRangeMultiplier));
            DistractionTimeMultiplier = RequirePositive(distractionTimeMultiplier, nameof(distractionTimeMultiplier));
            return this;
        }

        public DifficultyLevel WithMutantDamage(float multiplier)
        {
            MutantDamageMultiplier = RequirePositive(multiplier, nameof(multiplier));
            return this;
        }

        public DifficultyLevel WithScenario(float companionTimeMultiplier, int extraMutantsPerWave)
        {
            CompanionTimeMultiplier = RequirePositive(companionTimeMultiplier, nameof(companionTimeMultiplier));
            ExtraMutantsPerWave = extraMutantsPerWave;
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }
    }
}
