using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>The attack on the safe house after the medicine came home, from <c>Pharmacy.json</c>.</summary>
    public sealed class SiegeSettings
    {
        public const int DefaultWaveCount = 2;
        public const int DefaultMutantsPerWave = 3;
        public const float DefaultSecondsBetweenWaves = 30f;
        public const float DefaultHoldSeconds = 100f;
        public const float DefaultSpawnDistanceMetres = 30f;

        public const float DefaultBarricadeHitPoints = 3000f;

        public int WaveCount { get; private set; } = DefaultWaveCount;

        public int MutantsPerWave { get; private set; } = DefaultMutantsPerWave;

        public float SecondsBetweenWaves { get; private set; } = DefaultSecondsBetweenWaves;

        /// <summary>How long the house must hold; mutants still standing then give up.</summary>
        public float HoldSeconds { get; private set; } = DefaultHoldSeconds;

        /// <summary>How far from the house the attackers appear.</summary>
        public float SpawnDistanceMetres { get; private set; } = DefaultSpawnDistanceMetres;

        /// <summary>How much bashing a barricade takes in this scenario, where barricades can break.</summary>
        public float BarricadeHitPoints { get; private set; } = DefaultBarricadeHitPoints;

        public SiegeSettings WithBarricades(float hitPoints)
        {
            BarricadeHitPoints = RequirePositive(hitPoints, nameof(hitPoints));
            return this;
        }

        public SiegeSettings WithWaves(int waveCount, int mutantsPerWave, float secondsBetweenWaves)
        {
            WaveCount = waveCount >= 1 ? waveCount : throw new ArgumentOutOfRangeException(nameof(waveCount), waveCount, "At least one wave.");
            MutantsPerWave = mutantsPerWave >= 1
                ? mutantsPerWave
                : throw new ArgumentOutOfRangeException(nameof(mutantsPerWave), mutantsPerWave, "At least one mutant per wave.");
            SecondsBetweenWaves = RequirePositive(secondsBetweenWaves, nameof(secondsBetweenWaves));
            return this;
        }

        public SiegeSettings WithHold(float holdSeconds, float spawnDistanceMetres)
        {
            HoldSeconds = RequirePositive(holdSeconds, nameof(holdSeconds));
            SpawnDistanceMetres = RequirePositive(spawnDistanceMetres, nameof(spawnDistanceMetres));
            return this;
        }

        /// <summary>Fails when a wave would come after the hold is over.</summary>
        public SiegeSettings Validated()
        {
            float lastWave = (WaveCount - 1) * SecondsBetweenWaves;
            if (lastWave >= HoldSeconds)
            {
                throw new ArgumentException($"The last wave comes after {lastWave:0.#} s, but the house only has to hold {HoldSeconds:0.#} s.");
            }

            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }
    }
}
