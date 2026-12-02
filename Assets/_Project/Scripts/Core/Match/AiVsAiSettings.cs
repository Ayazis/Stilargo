using System;

namespace Stilargo.Core.Match
{
    /// <summary>
    /// Tunable values for watching two AI commanders play each other, loaded from <c>AiVsAi.json</c>. Off by default,
    /// so the player commands their own side.
    /// </summary>
    public sealed class AiVsAiSettings
    {
        public const float DefaultTimeScale = 1f;
        public const float DefaultLogIntervalSeconds = 10f;
        public const float MaxTimeScale = 10f;

        /// <summary>True when the same AI that plays the rival also commands the player's side.</summary>
        public bool IsEnabled { get; private set; }

        /// <summary>How fast the match runs while two AIs play, so a long match can be watched or logged quicker.</summary>
        public float TimeScale { get; private set; } = DefaultTimeScale;

        /// <summary>Game seconds between two status lines in the match log.</summary>
        public float LogIntervalSeconds { get; private set; } = DefaultLogIntervalSeconds;

        public AiVsAiSettings Enabled()
        {
            IsEnabled = true;
            return this;
        }

        public AiVsAiSettings WithTimeScale(float timeScale)
        {
            if (!(timeScale > 0f) || timeScale > MaxTimeScale)
            {
                throw new ArgumentOutOfRangeException(nameof(timeScale), timeScale, $"Must be above 0 and at most {MaxTimeScale}.");
            }

            TimeScale = timeScale;
            return this;
        }

        public AiVsAiSettings WithLogInterval(float seconds)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive and finite.");
            }

            LogIntervalSeconds = seconds;
            return this;
        }
    }
}
