using System;
using System.Collections.Generic;
using System.Linq;

namespace Stilargo.Core.Soldiers
{
    /// <summary>
    /// Tunable values for soldiers, loaded from <c>Soldiers.json</c>. Defaults match the shipped file; every setter validates.
    /// </summary>
    public sealed class SoldierSettings
    {
        public const int DefaultMaxLevel = 10;
        public const float DefaultHitChancePerMarksmanshipLevel = 0.02f;
        public const float DefaultMaxHitChance = 0.95f;
        public const float DefaultSightMetresPerReconLevel = 0.5f;
        public const int DefaultStartingLevelMin = 0;
        public const int DefaultStartingLevelMax = 3;

        public static readonly IReadOnlyList<string> DefaultNamePool = new[]
        {
            "Abel", "Bruno", "Carla", "Dario", "Elena", "Fausto", "Giulia", "Hugo", "Ines", "Jonas",
            "Klara", "Luca", "Marta", "Nico", "Olga", "Pietro", "Rosa", "Sven", "Tomas", "Vera",
        };

        public int MaxLevel { get; private set; } = DefaultMaxLevel;

        /// <summary>Added to the weapon's hit chance for every Marksmanship level.</summary>
        public float HitChancePerMarksmanshipLevel { get; private set; } = DefaultHitChancePerMarksmanshipLevel;

        /// <summary>Marksmanship never lifts hit chance above this; a base value already above it is kept.</summary>
        public float MaxHitChance { get; private set; } = DefaultMaxHitChance;

        /// <summary>Added to sight range, in metres, for every Recon level.</summary>
        public float SightMetresPerReconLevel { get; private set; } = DefaultSightMetresPerReconLevel;

        public int StartingLevelMin { get; private set; } = DefaultStartingLevelMin;

        public int StartingLevelMax { get; private set; } = DefaultStartingLevelMax;

        public IReadOnlyList<string> NamePool { get; private set; } = DefaultNamePool;

        public SoldierSettings WithMaxLevel(int maxLevel)
        {
            if (maxLevel < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "Max level must be at least 1.");
            }

            if (StartingLevelMax > maxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(maxLevel), maxLevel, "Max level must be at least the highest starting level.");
            }

            MaxLevel = maxLevel;
            return this;
        }

        public SoldierSettings WithMarksmanship(float hitChancePerLevel, float maxHitChance)
        {
            RequireFraction(hitChancePerLevel, nameof(hitChancePerLevel));
            RequireFraction(maxHitChance, nameof(maxHitChance));
            HitChancePerMarksmanshipLevel = hitChancePerLevel;
            MaxHitChance = maxHitChance;
            return this;
        }

        public SoldierSettings WithSightPerReconLevel(float metres)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, "Sight per Recon level must be zero or more and finite.");
            }

            SightMetresPerReconLevel = metres;
            return this;
        }

        public SoldierSettings WithStartingLevels(int min, int max)
        {
            if (min < 0 || max < min)
            {
                throw new ArgumentOutOfRangeException(nameof(min), min, "Starting levels need 0 <= min <= max.");
            }

            if (max > MaxLevel)
            {
                throw new ArgumentOutOfRangeException(nameof(max), max, "The highest starting level must not exceed the max level.");
            }

            StartingLevelMin = min;
            StartingLevelMax = max;
            return this;
        }

        public SoldierSettings WithNamePool(IEnumerable<string> names)
        {
            if (names == null)
            {
                throw new ArgumentNullException(nameof(names));
            }

            string[] pool = names.ToArray();
            if (pool.Length == 0)
            {
                throw new ArgumentException("The name pool must not be empty.", nameof(names));
            }

            if (pool.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException("The name pool must not contain blank names.", nameof(names));
            }

            NamePool = pool;
            return this;
        }

        private static void RequireFraction(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, value, "Must be in [0, 1].");
            }
        }
    }
}
