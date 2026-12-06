using System;

namespace Stilargo.Core.City
{
    /// <summary>
    /// The hills that close the view beyond the play area, loaded from <c>Skyline.json</c>: a ring of rolling ground
    /// starting some way past the map edge.
    /// </summary>
    public sealed class SkylineSettings
    {
        public const float DefaultGapMetres = 150f;
        public const float DefaultDepthMetres = 900f;
        public const float DefaultMaxHeightMetres = 90f;
        public const int DefaultSegments = 96;
        private const int MinSegments = 8;

        public bool IsEnabled { get; private set; } = true;

        /// <summary>Flat ground between the map edge and the foot of the hills.</summary>
        public float GapMetres { get; private set; } = DefaultGapMetres;

        /// <summary>How far the hills reach outwards.</summary>
        public float DepthMetres { get; private set; } = DefaultDepthMetres;

        public float MaxHeightMetres { get; private set; } = DefaultMaxHeightMetres;

        /// <summary>Points around the ring; more gives a smoother skyline.</summary>
        public int Segments { get; private set; } = DefaultSegments;

        public SkylineSettings Disabled()
        {
            IsEnabled = false;
            return this;
        }

        public SkylineSettings WithShape(float gapMetres, float depthMetres, float maxHeightMetres)
        {
            if (!(gapMetres >= 0f) || !(depthMetres > 0f) || !(maxHeightMetres > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(depthMetres), "Gap must be zero or more; depth and height must be positive.");
            }

            GapMetres = gapMetres;
            DepthMetres = depthMetres;
            MaxHeightMetres = maxHeightMetres;
            return this;
        }

        public SkylineSettings WithSegments(int segments)
        {
            if (segments < MinSegments)
            {
                throw new ArgumentOutOfRangeException(nameof(segments), segments, $"Must be at least {MinSegments}.");
            }

            Segments = segments;
            return this;
        }
    }
}
