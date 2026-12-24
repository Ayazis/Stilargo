using System;
using Stilargo.Core.Scenarios;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The <c>siege</c> part of <c>Pharmacy.json</c>: the attack on the house once the medicine is home.</summary>
    [Serializable]
    public sealed class PharmacySiegeEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private int waveCount = SiegeSettings.DefaultWaveCount;
        [SerializeField] private int mutantsPerWave = SiegeSettings.DefaultMutantsPerWave;
        [SerializeField] private float secondsBetweenWaves = SiegeSettings.DefaultSecondsBetweenWaves;
        [SerializeField] private float holdSeconds = SiegeSettings.DefaultHoldSeconds;
        [SerializeField] private float spawnDistanceMetres = SiegeSettings.DefaultSpawnDistanceMetres;
        [SerializeField] private float barricadeHitPoints = SiegeSettings.DefaultBarricadeHitPoints;

        public SiegeSettings ToSettings()
        {
            return new SiegeSettings()
                .WithWaves(waveCount, mutantsPerWave, secondsBetweenWaves)
                .WithHold(holdSeconds, spawnDistanceMetres)
                .WithBarricades(barricadeHitPoints)
                .Validated();
        }
    }
}
