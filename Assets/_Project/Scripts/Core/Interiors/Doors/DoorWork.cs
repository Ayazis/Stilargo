using System;

namespace Stilargo.Core.Interiors.Doors
{
    /// <summary>One soldier's job on one door and the time it still needs.</summary>
    public sealed class DoorWork
    {
        private readonly float _totalSeconds;

        public DoorWork(Door door, DoorJob job, float seconds)
        {
            Door = door ?? throw new ArgumentNullException(nameof(door));
            Job = job;
            _totalSeconds = seconds > 0f ? seconds : throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Must be positive.");
            RemainingSeconds = seconds;
        }

        public Door Door { get; }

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
