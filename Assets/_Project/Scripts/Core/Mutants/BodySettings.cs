using System;

namespace Stilargo.Core.Mutants
{
    /// <summary>How long a silently felled mutant lies there, and how other mutants find it; the <c>bodies</c> section of <c>Mutants.json</c>.</summary>
    public sealed class BodySettings
    {
        public const float DefaultLieSeconds = 600f;
        public const float DefaultSightMetres = 10f;
        public const float DefaultWakeReachMetres = 1.5f;

        /// <summary>How long a dead body that nobody carries or hid stays before it goes the way of any other corpse.</summary>
        public float LieSeconds { get; private set; } = DefaultLieSeconds;

        /// <summary>From how far a mutant recognises a body on the ground.</summary>
        public float SightMetres { get; private set; } = DefaultSightMetres;

        /// <summary>How close a mutant has to come to shake an unconscious one awake.</summary>
        public float WakeReachMetres { get; private set; } = DefaultWakeReachMetres;

        public BodySettings WithLieTime(float seconds)
        {
            LieSeconds = RequirePositive(seconds, nameof(seconds));
            return this;
        }

        public BodySettings WithDiscovery(float sightMetres, float wakeReachMetres)
        {
            SightMetres = RequirePositive(sightMetres, nameof(sightMetres));
            WakeReachMetres = RequirePositive(wakeReachMetres, nameof(wakeReachMetres));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }
    }
}
