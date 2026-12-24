using System;
using System.Linq;
using Stilargo.Core.Difficulties;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Difficulty.json</c>: the difficulties the settings menu offers.</summary>
    [Serializable]
    public sealed class DifficultyConfig
    {
        public const string FileName = "Difficulty.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string defaultLevel = string.Empty;
        [SerializeField] private DifficultyEntry[] levels = Array.Empty<DifficultyEntry>();

        public static DifficultyLevels Load()
        {
            return ConfigFile.Read<DifficultyConfig>(FileName).ToLevels();
        }

        public DifficultyLevels ToLevels()
        {
            try
            {
                return new DifficultyLevels(levels.Select(entry => entry.ToLevel()), defaultLevel);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
