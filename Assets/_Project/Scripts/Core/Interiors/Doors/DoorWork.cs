using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One soldier's job on one door or window and the time it still needs.</summary>
    public sealed class DoorWork
    {
        private readonly float _totalSeconds;

        public DoorWork(IBarricadable place, DoorJob job, float seconds)
        {
            Place = place ?? throw new ArgumentNullException(nameof(place));
            Job = job;
            _totalSeconds = seconds > 0f ? seconds : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive.");
            RemainingSeconds = seconds;
        }

        public IBarricadable Place { get; }

        /// <summary>The door being worked on; null for a window.</summary>
        public Door Door => Place as Door;

        public DoorJob Job { get; }

        public float RemainingSeconds { get; private set; }

        public float Progress => 1f - (RemainingSeconds / _totalSeconds);

        public bool IsDone => RemainingSeconds <= 0f;

        public void Tick(float seconds)
        {
            RemainingSeconds = Math.Max(0f, RemainingSeconds - seconds);
        }
    }
}
