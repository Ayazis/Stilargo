using System;
using Stilargo.Core.Difficulties;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One of the <c>levels</c> in <c>Difficulty.json</c>.</summary>
    [Serializable]
    public sealed class DifficultyEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private string description = string.Empty;
        [SerializeField] private float mutantNoticeTimeMultiplier = 1f;
        [SerializeField] private float mutantSightRangeMultiplier = 1f;
        [SerializeField] private float mutantDistractionTimeMultiplier = 1f;
        [SerializeField] private float mutantDamageMultiplier = 1f;
        [SerializeField] private float companionTimeMultiplier = 1f;
        [SerializeField] private int extraMutantsPerWave;
        [SerializeField] private bool isPlayerInvulnerable;
        [SerializeField] private bool isCompanionStable;

        public DifficultyLevel ToLevel()
        {
            DifficultyLevel level = new DifficultyLevel(name, description)
                .WithSenses(mutantNoticeTimeMultiplier, mutantSightRangeMultiplier, mutantDistractionTimeMultiplier)
                .WithMutantDamage(mutantDamageMultiplier)
                .WithScenario(companionTimeMultiplier, extraMutantsPerWave);
            if (isPlayerInvulnerable)
            {
                level.WithInvulnerablePlayer();
            }

            if (isCompanionStable)
            {
                level.WithStableCompanion();
            }

            return level;
        }
    }
}
