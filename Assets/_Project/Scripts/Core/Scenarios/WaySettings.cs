using System;

namespace Stilargo.Core.Scenarios
{
    /// <summary>
    /// The <c>way</c> part of <c>Pharmacy.json</c>: what stands and walks on the open ground between either house and the
    /// boat, so that getting there and back takes sneaking.
    /// </summary>
    public sealed class WaySettings
    {
        public const float DefaultClearOfHousesMetres = 13f;
        public const float DefaultThicketSpacingMetres = 8f;
        public const float DefaultThicketLengthMetres = 5f;
        public const float DefaultThicketDepthMetres = 1.5f;
        public const float DefaultThicketHeightMetres = 2.2f;
        public const int DefaultPatrolCount = 2;
        public const float DefaultPatrolBeatMetres = 12f;

        /// <summary>How far thickets and patrols keep from the middle of the house and from the boat.</summary>
        public float ClearOfHousesMetres { get; private set; } = DefaultClearOfHousesMetres;

        /// <summary>From one thicket to the next along the way.</summary>
        public float ThicketSpacingMetres { get; private set; } = DefaultThicketSpacingMetres;

        /// <summary>How wide a thicket stands across the way.</summary>
        public float ThicketLengthMetres { get; private set; } = DefaultThicketLengthMetres;

        public float ThicketDepthMetres { get; private set; } = DefaultThicketDepthMetres;

        /// <summary>Taller than anyone's eyes, or it hides nobody.</summary>
        public float ThicketHeightMetres { get; private set; } = DefaultThicketHeightMetres;

        /// <summary>How many mutants walk up and down across the way on each bank; 0 for none.</summary>
        public int PatrolCount { get; private set; } = DefaultPatrolCount;

        /// <summary>How far each of them walks before it turns.</summary>
        public float PatrolBeatMetres { get; private set; } = DefaultPatrolBeatMetres;

        public WaySettings WithClearance(float metres)
        {
            ClearOfHousesMetres = RequirePositive(metres, nameof(metres));
            return this;
        }

        public WaySettings WithThickets(float spacingMetres, float lengthMetres, float depthMetres)
        {
            ThicketSpacingMetres = RequirePositive(spacingMetres, nameof(spacingMetres));
            ThicketLengthMetres = RequirePositive(lengthMetres, nameof(lengthMetres));
            ThicketDepthMetres = RequirePositive(depthMetres, nameof(depthMetres));
            return this;
        }

        public WaySettings WithThicketHeight(float metres)
        {
            ThicketHeightMetres = RequirePositive(metres, nameof(metres));
            return this;
        }

        public WaySettings WithPatrols(int count, float beatMetres)
        {
            PatrolCount = count >= 0 ? count : throw new ArgumentOutOfRangeException(nameof(count), count, "Must be zero or more.");
            PatrolBeatMetres = RequirePositive(beatMetres, nameof(beatMetres));
            return this;
        }

        private static float RequirePositive(float value, string name)
        {
            return value > 0f && !float.IsInfinity(value) ? value : throw new ArgumentOutOfRangeException(name, value, "Must be positive and finite.");
        }
    }
}
