using System;
using Stilargo.Core.Match;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>Match.json</c>. Defaults match a new <see cref="MatchSettings"/>.</summary>
    [Serializable]
    public sealed class MatchConfig
    {
        public const string FileName = "Match.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private float timeLimitSeconds = MatchSettings.DefaultTimeLimitSeconds;

        public static MatchSettings Load()
        {
            return ConfigFile.Read<MatchConfig>(FileName).ToSettings();
        }

        public MatchSettings ToSettings()
        {
            try
            {
                return new MatchSettings().WithTimeLimit(timeLimitSeconds);
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
