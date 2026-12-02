using System;
using Stilargo.Core.Match;
using UnityEngine;

namespace Stilargo.Infrastructure.Config
{
    /// <summary>The shape of <c>AiVsAi.json</c>. Defaults match a new <see cref="AiVsAiSettings"/>: off.</summary>
    [Serializable]
    public sealed class AiVsAiConfig
    {
        public const string FileName = "AiVsAi.json";

        // JsonUtility maps field names to JSON keys, so these fields are named like the keys instead of _camelCase.
        [SerializeField] private bool enabled;
        [SerializeField] private float timeScale = AiVsAiSettings.DefaultTimeScale;
        [SerializeField] private float logIntervalSeconds = AiVsAiSettings.DefaultLogIntervalSeconds;

        public static AiVsAiSettings Load()
        {
            return ConfigFile.Read<AiVsAiConfig>(FileName).ToSettings();
        }

        public AiVsAiSettings ToSettings()
        {
            try
            {
                var settings = new AiVsAiSettings().WithTimeScale(timeScale).WithLogInterval(logIntervalSeconds);
                return enabled ? settings.Enabled() : settings;
            }
            catch (ArgumentException exception)
            {
                throw new InvalidOperationException($"{FileName} is invalid: {exception.Message}", exception);
            }
        }
    }
}
