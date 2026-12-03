using System;

namespace Stilargo.Core.Match
{
    /// <summary>Counts match time up to the time limit.</summary>
    public sealed class MatchClock
    {
        private readonly MatchSettings _settings;

        public MatchClock(MatchSettings settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        public float ElapsedSeconds { get; private set; }

        public float RemainingSeconds => Math.Max(0f, _settings.TimeLimitSeconds - ElapsedSeconds);

        public bool IsOver => ElapsedSeconds >= _settings.TimeLimitSeconds;

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds >= 0f) || float.IsInfinity(deltaSeconds))
            {
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds), deltaSeconds, "Delta time must be zero or more and finite.");
            }

            ElapsedSeconds = Math.Min(_settings.TimeLimitSeconds, ElapsedSeconds + deltaSeconds);
        }
    }
}
