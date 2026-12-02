using System;
using System.Linq;
using Stilargo.Core.Rival;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>AiProfiles.json</c>: the AI styles and difficulties, and what each side starts with.</summary>
    [Serializable]
    public sealed class AiProfilesConfig
    {
        public const string FileName = "AiProfiles.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private string rivalStyle = string.Empty;
        [SerializeField] private string rivalDifficulty = string.Empty;
        [SerializeField] private string playerStyle = string.Empty;
        [SerializeField] private string playerDifficulty = string.Empty;
        [SerializeField] private AiStyleEntry[] styles = Array.Empty<AiStyleEntry>();
        [SerializeField] private AiDifficultyEntry[] difficulties = Array.Empty<AiDifficultyEntry>();

        public static AiProfiles Load()
        {
            return ConfigFile.Read<AiProfilesConfig>(FileName).ToProfiles();
        }

        public AiProfiles ToProfiles()
        {
            try
            {
                var profiles = new AiProfiles(
                    styles.Select(entry => entry.ToStyle()).ToList(),
                    difficulties.Select(entry => entry.ToDifficulty()).ToList());
                return profiles.WithStarts(
                    new AiProfileChoice(rivalStyle, rivalDifficulty),
                    new AiProfileChoice(playerStyle, playerDifficulty));
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
