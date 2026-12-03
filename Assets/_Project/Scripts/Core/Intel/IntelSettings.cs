using System;

namespace Stilargo.Core.Intel
{
    /// <summary>
    /// Tunable values for what a team knows about the other side, loaded from <c>Ownership.json</c>. Defaults match the
    /// shipped file; every setter validates.
    /// </summary>
    public sealed class IntelSettings
    {
        public const float DefaultCloseLookMetres = 15f;
        public const int DefaultScoutReconLevel = 4;
        public const float DefaultLastKnownMarkerSeconds = 60f;

        /// <summary>Any unit this close to a building's door, with the door in sight, learns its owner.</summary>
        public float CloseLookMetres { get; private set; } = DefaultCloseLookMetres;

        /// <summary>A soldier with at least this Recon level learns a building's owner anywhere within their sight.</summary>
        public int ScoutReconLevel { get; private set; } = DefaultScoutReconLevel;

        /// <summary>How long a last-known enemy marker stays after the enemy left sight.</summary>
        public float LastKnownMarkerSeconds { get; private set; } = DefaultLastKnownMarkerSeconds;

        public IntelSettings WithCloseLook(float metres)
        {
            if (!(metres >= 0f) || float.IsInfinity(metres))
            {
                throw new ArgumentOutOfRangeException(nameof(metres), metres, "Close look distance must be zero or more and finite.");
            }

            CloseLookMetres = metres;
            return this;
        }

        public IntelSettings WithScoutReconLevel(int level)
        {
            if (level < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(level), level, "Scout Recon level must not be negative.");
            }

            ScoutReconLevel = level;
            return this;
        }

        public IntelSettings WithLastKnownMarkerSeconds(float seconds)
        {
            if (!(seconds > 0f) || float.IsInfinity(seconds))
            {
                throw new ArgumentOutOfRangeException(nameof(seconds), seconds, "Marker time must be positive and finite.");
            }

            LastKnownMarkerSeconds = seconds;
            return this;
        }
    }
}
