using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// A run of the Pharmacy scenario that the exe plays by itself, to find faults and measure how hard it is. Off unless
    /// the exe is started for it.
    /// </summary>
    public sealed class PlaytestSettings
    {
        public const float DefaultSpeed = 3f;
        public const float DefaultDamageShare = 0.01f;
        public const float DefaultSightShare = 0.1f;

        /// <param name="outputFolder">Where its screenshots go.</param>
        /// <param name="speed">How many times faster than real time it plays.</param>
        /// <param name="damageShare">The share of a mutant's damage that gets through; a little keeps the count of hits going.</param>
        public PlaytestSettings(string outputFolder, float speed, float damageShare)
        {
            OutputFolder = string.IsNullOrWhiteSpace(outputFolder) ? throw new ArgumentException("A playtest needs a folder.", nameof(outputFolder)) : outputFolder;
            Speed = speed > 0f ? speed : throw new ArgumentOutOfRangeException(nameof(speed), speed, "Must be positive.");
            DamageShare = damageShare > 0f && damageShare <= 1f
                ? damageShare
                : throw new ArgumentOutOfRangeException(nameof(damageShare), damageShare, "Must be above 0 and at most 1.");
        }

        private PlaytestSettings()
        {
        }

        public static PlaytestSettings Off { get; } = new PlaytestSettings();

        public bool IsRequested => OutputFolder != null;

        public string OutputFolder { get; }

        public float Speed { get; } = DefaultSpeed;

        public float DamageShare { get; } = 1f;

        /// <summary>The share of their range that mutants see, so a run can get to every step; 1 for the real game.</summary>
        public float SightShare { get; private set; } = 1f;

        /// <summary>Stops once the knife is found.</summary>
        public bool IsFirstActOnly { get; private set; }

        public PlaytestSettings WithSight(float share)
        {
            SightShare = share > 0f && share <= 1f ? share : throw new ArgumentOutOfRangeException(nameof(share), share, "Must be above 0 and at most 1.");
            return this;
        }

        public PlaytestSettings FirstActOnly(bool isOnly)
        {
            IsFirstActOnly = isOnly;
            return this;
        }
    }
}
