using System;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>One entry of <c>difficulties</c> in <c>AiProfiles.json</c>: multipliers on the base AI values; 1 keeps them.</summary>
    [Serializable]
    public sealed class AiDifficultyEntry
    {
        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string name = string.Empty;
        [SerializeField] private float reconsiderSeconds = 1f;
        [SerializeField] private float minCommitSeconds = 1f;
        [SerializeField] private float switchMargin = 1f;
        [SerializeField] private float enemyMemorySeconds = 1f;

        public AiDifficulty ToDifficulty()
        {
            try
            {
                return new AiDifficulty(name)
                    .WithTiming(reconsiderSeconds, minCommitSeconds, switchMargin)
                    .WithMemory(enemyMemorySeconds);
            }
            catch (ArgumentException exception)
            {
                throw new ArgumentException($"difficulty '{name}': {exception.Message}", exception);
            }
        }
    }
}
