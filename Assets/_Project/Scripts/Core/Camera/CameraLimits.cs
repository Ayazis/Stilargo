using System;

namespace Stilargo.Core.Camera
{
    /// <summary>
    /// How low, high and flat the RTS camera may go, loaded from <c>Camera.json</c>. A low minimum height with a flat
    /// tilt lets the camera come down almost to eye level, to look into rooms and along streets.
    /// </summary>
    public sealed class CameraLimits
    {
        public const float DefaultMinHeightMetres = 2f;
        public const float DefaultMaxHeightMetres = 60f;
        public const float DefaultMinTiltDegrees = PitchLimits.LowestAllowedDegrees;
        public const float DefaultMaxTiltDegrees = 85f;
        public const float DefaultStartHeightMetres = 12f;

        public float MinHeightMetres { get; private set; } = DefaultMinHeightMetres;

        public float MaxHeightMetres { get; private set; } = DefaultMaxHeightMetres;

        /// <summary>How high the camera starts above the soldiers when the match opens; kept within the height range.</summary>
        public float StartHeightMetres { get; private set; } = DefaultStartHeightMetres;

        public PitchLimits Tilt { get; private set; } = new PitchLimits(DefaultMinTiltDegrees, DefaultMaxTiltDegrees);

        public CameraLimits WithHeight(float minMetres, float maxMetres)
        {
            if (!(minMetres > 0f) || !(maxMetres >= minMetres) || float.IsInfinity(maxMetres))
            {
                throw new ArgumentOutOfRangeException(nameof(minMetres), $"Camera heights need 0 < min ({minMetres}) <= max ({maxMetres}).");
            }

            MinHeightMetres = minMetres;
            MaxHeightMetres = maxMetres;
            return this;
        }

        public CameraLimits WithStartHeight(float metres)
        {
            if (!(metres >= MinHeightMetres) || metres > MaxHeightMetres)
            {
                throw new ArgumentOutOfRangeException(nameof(metres), $"Start height {metres} must lie within {MinHeightMetres}..{MaxHeightMetres} m.");
            }

            StartHeightMetres = metres;
            return this;
        }

        public CameraLimits WithTilt(float minDegrees, float maxDegrees)
        {
            Tilt = new PitchLimits(minDegrees, maxDegrees);
            return this;
        }
    }
}
