using System;

namespace Stilargo.Core.Match
{
    /// <summary>Tunable values from <c>Match.json</c>: how long a match lasts before territory decides it.</summary>
    public sealed class MatchSettings
    {
        public const float DefaultTimeLimitSeconds = 1500f;

        /// <summary>When this runs out, the side with the larger share of the buildings wins.</summary>
        public float TimeLimitSeconds { get; private set; } = DefaultTimeLimitSeconds;

        public MatchSettings WithTimeLimit(float seconds)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive and finite.");
            }

            TimeLimitSeconds = seconds;
            return this;
        }
    }
}
